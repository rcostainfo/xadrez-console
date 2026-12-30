using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Fila;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Ranking;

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
    .AddErrorDescriber<ErrosEmPortugues>();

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

int tentativasPorMinuto = builder.Configuration.GetValue("Limites:ContaPorMinuto", 10);
servicos.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(ContasEndpoints.LimiteDeTentativas, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = tentativasPorMinuto, Window = TimeSpan.FromMinutes(1) }));
});

servicos.ConfigureHttpJsonOptions(o => ConfigurarJson(o.SerializerOptions));
servicos.AddSignalR(o =>
    {
        o.AddFilter<FiltroDeErros>();
        o.MaximumReceiveMessageSize = 4 * 1024;
        // Percebe uma queda em até 15 s (o padrão é 30). O cliente usa os mesmos valores.
        o.KeepAliveInterval = TimeSpan.FromSeconds(5);
        o.ClientTimeoutInterval = TimeSpan.FromSeconds(15);
    })
    .AddJsonProtocol(o => ConfigurarJson(o.PayloadSerializerOptions));

servicos.AddSingleton(TimeProvider.System);
servicos.AddSingleton<GerenciadorDePartidas>();
servicos.AddHostedService<Inicializacao>();
servicos.AddSingleton<Emparelhador>();
servicos.AddHostedService(s => s.GetRequiredService<Emparelhador>());
servicos.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapearContas();
app.MapearPartidas();
app.MapearRanking();
app.MapHub<PartidaHub>("/hub/partida");
app.MapHub<FilaHub>("/hub/fila");
app.Run();

static void ConfigurarJson(JsonSerializerOptions o) =>
    o.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

static Task Responder(HttpContext http, int status)
{
    http.Response.StatusCode = status;
    return Task.CompletedTask;
}

public partial class Program;
