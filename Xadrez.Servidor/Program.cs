using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Email;
using Xadrez.Servidor.Fila;
using Xadrez.Servidor.Limites;
using Xadrez.Servidor.Moderacao;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Problemas;
using Xadrez.Servidor.Ranking;
using Xadrez.Servidor.Torneios;

var builder = WebApplication.CreateBuilder(args);
var servicos = builder.Services;

string conexao = builder.Configuration.GetConnectionString("Banco")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Banco.");
servicos.AddDbContextFactory<Banco>(o => o.UseNpgsql(conexao));

servicos.AddIdentityCore<Usuario>(o =>
    {
        // Tamanho protege mais que exigir símbolos (NIST SP 800-63B).
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<Banco>()
    .AddSignInManager()
    .AddUserValidator<ValidadorDeNome>()
    .AddPasswordValidator<ValidadorDeSenha>()
    .AddErrorDescriber<ErrosEmPortugues>()
    .AddDefaultTokenProviders();
// Validade dos links enviados por e-mail.
servicos.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(2));
// Trocar a senha ou excluir a conta derruba as outras sessões em até este tempo, e na hora as
// conexões em tempo real (ver ConexoesAbertas).
servicos.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

// As chaves que assinam os cookies precisam sobreviver a uma atualização, ou todos sairiam da conta.
if (builder.Configuration["Chaves:Pasta"] is { Length: > 0 } pasta)
{
    servicos.AddDataProtection().SetApplicationName("xadrez").PersistKeysToFileSystem(new DirectoryInfo(pasta));
}

servicos.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
servicos.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "xadrez";
    // Strict impede que outros sites usem a sessão, tanto na API quanto no WebSocket.
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromDays(30);
    // A API responde com status; não existe página de login para onde redirecionar.
    o.Events.OnRedirectToLogin = c => Responder(c.HttpContext, StatusCodes.Status401Unauthorized);
    o.Events.OnRedirectToAccessDenied = c => Responder(c.HttpContext, StatusCodes.Status403Forbidden);
});
servicos.AddAuthorization();

var limites = Ler<OpcoesDeLimites>("Limites");
servicos.AddSingleton(limites);
servicos.AddRateLimiter(o => LimitesDeUso.Configurar(o, limites));
// O maior pedido legítimo é uma mensagem de 500 caracteres.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64 * 1024);

servicos.ConfigureHttpJsonOptions(o => ConfigurarJson(o.SerializerOptions));
servicos.AddSignalR(o =>
    {
        o.AddFilter<FiltroDeErros>();
        o.AddFilter<ConexoesAbertas>();
        o.MaximumReceiveMessageSize = 4 * 1024;
        // Percebe uma queda em até 15 s (o padrão é 30). O cliente usa os mesmos valores.
        o.KeepAliveInterval = TimeSpan.FromSeconds(5);
        o.ClientTimeoutInterval = TimeSpan.FromSeconds(15);
    })
    .AddJsonProtocol(o => ConfigurarJson(o.PayloadSerializerOptions));

servicos.AddSingleton(TimeProvider.System);
servicos.AddSingleton<ConexoesAbertas>();
servicos.AddSingleton<Avisos>();
servicos.AddSingleton<GerenciadorDePartidas>();
servicos.AddHostedService<Inicializacao>();
servicos.AddSingleton<Emparelhador>();
servicos.AddHostedService(s => s.GetRequiredService<Emparelhador>());
servicos.AddSingleton<Classificacoes>();
servicos.AddSingleton<Arena>();
servicos.AddHostedService(s => s.GetRequiredService<Arena>());
servicos.AddProblemDetails();
servicos.AddHealthChecks().AddCheck<VerificacaoDoBanco>("banco");

servicos.AddSingleton(Ler<OpcoesDoSite>("Site"));
servicos.AddSingleton<MensagensDaConta>();
servicos.AddSingleton<DadosPessoais>();
var email = Ler<OpcoesDeEmail>("Email");
servicos.AddSingleton<ICarteiro>(s => email.Servidor is { Length: > 0 } ? new CarteiroSmtp(email)
    : builder.Environment.IsDevelopment() ? ActivatorUtilities.CreateInstance<CarteiroDeDesenvolvimento>(s)
    : new CarteiroDesligado());

servicos.AddSingleton(Ler<OpcoesDeAnalise>("Analise"));
servicos.AddSingleton<AnalisadorDePartidas>();
servicos.AddHostedService(s => s.GetRequiredService<AnalisadorDePartidas>());

var app = builder.Build();

if (args is ["promover", var nome])
{
    return await PromoverAsync(app.Services, nome);
}

app.UseExceptionHandler();
app.Use((http, proximo) =>
{
    var cabecalhos = http.Response.Headers;
    // Só o próprio site: nada de scripts, quadros ou envios para fora. O wasm é do Stockfish.
    cabecalhos.ContentSecurityPolicy = "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; "
        + "style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; "
        + "object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
    cabecalhos.XContentTypeOptions = "nosniff";
    cabecalhos["Referrer-Policy"] = "same-origin";
    return proximo(http);
});
// Em desenvolvimento o Vite serve o site; publicado, ele fica em wwwroot.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
        c.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache"
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapearContas();
app.MapearPartidas();
app.MapearAmigos();
app.MapearConversas();
app.MapearRanking();
app.MapearProblemas();
app.MapearModeracao();
app.MapearTorneios();
app.MapGet("/api/site", (OpcoesDoSite site, ICarteiro carteiro) => new { site.Contato, EnviaEmail = carteiro.Ativo });
app.MapHealthChecks("/saude");
app.MapHub<PartidaHub>("/hub/partida");
app.MapHub<FilaHub>("/hub/fila");
app.MapHub<AvisosHub>("/hub/avisos");
app.MapHub<TorneioHub>("/hub/torneio");
app.MapFallback("/api/{**resto}", () => Results.NotFound());
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache"
});
app.Run();
return 0;

T Ler<T>(string secao) where T : new() => builder.Configuration.GetSection(secao).Get<T>() ?? new T();

static void ConfigurarJson(JsonSerializerOptions o) =>
    o.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

// Uso: dotnet Xadrez.Servidor.dll promover NOME. Dá acesso à moderação.
static async Task<int> PromoverAsync(IServiceProvider servicos, string nome)
{
    await using Banco db = await servicos.GetRequiredService<IDbContextFactory<Banco>>().CreateDbContextAsync();
    string normalizado = nome.ToUpperInvariant();
    int alterados = await db.Users.Where(u => u.NormalizedUserName == normalizado && u.ExcluidoEm == null)
        .ExecuteUpdateAsync(s => s.SetProperty(u => u.Moderador, true));
    Console.WriteLine(alterados == 1 ? $"{nome} agora é da moderação." : $"Não existe a conta {nome}.");
    return alterados == 1 ? 0 : 1;
}

static Task Responder(HttpContext http, int status)
{
    http.Response.StatusCode = status;
    return Task.CompletedTask;
}

public partial class Program;
