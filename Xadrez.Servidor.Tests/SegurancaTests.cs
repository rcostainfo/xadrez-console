using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Limites;
using Xadrez.Servidor.Moderacao;

namespace Xadrez.Servidor.Tests;

public sealed class SegurancaTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private const string Senha = "senha-segura";

    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private static async Task<string?> ErroDe(Task<HttpResponseMessage> pedido)
    {
        HttpResponseMessage resposta = await pedido;
        return resposta.IsSuccessStatusCode ? null : await resposta.Content.ReadAsStringAsync();
    }

    private static Task<HttpResponseMessage> Post(Cliente c, string caminho, object corpo) =>
        c.Http.PostAsJsonAsync($"/api{caminho}", corpo);

    private Task<string?> RegistrarAsync(string nome, string senha) =>
        ErroDe(Post(new Cliente(ambiente, nome), "/conta/registrar", new { nome, senha }));

    private async Task<Cliente> OutroNavegadorAsync(Cliente c)
    {
        var outro = new Cliente(ambiente, c.Nome);
        Assert.Null(await ErroDe(Post(outro, "/conta/entrar", new { nome = c.Nome, senha = Senha })));
        return outro;
    }

    private HttpClient ComLimite(string nome, int valor) => ambiente.Servidor
        .WithWebHostBuilder(b => b.UseSetting($"Limites:{nome}", $"{valor}"))
        .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Fact]
    public async Task VisitanteNaoSorteiaProblemasSemParar()
    {
        using HttpClient visitante = ComLimite("SorteiosPorMinuto", 2);
        for (int i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await visitante.PostAsync("/api/problemas/proximo", null)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, (await visitante.PostAsync("/api/problemas/proximo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitante.GetAsync("/api/ranking/blitz")).StatusCode);
    }

    [Fact]
    public async Task TodaAApiTemLimiteMasOsArquivosDoSiteNao()
    {
        using HttpClient visitante = ComLimite("PedidosPorMinuto", 1);
        Assert.Equal(HttpStatusCode.OK, (await visitante.GetAsync("/api/ranking/blitz")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await visitante.GetAsync("/api/torneios")).StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await visitante.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task ConvitesEPedidosDeAmizadeDividemOMesmoLimite()
    {
        using HttpClient ana = ComLimite("AcoesSeguidas", 2);
        (await ana.PostAsJsonAsync("/api/conta/registrar", new { nome = Unico("ana"), senha = Senha })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await ana.PostAsJsonAsync("/api/partidas", new { minutos = 5, incremento = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ana.PostAsJsonAsync("/api/amigos/pedir", new { nome = "ninguem" })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await ana.PostAsJsonAsync("/api/partidas", new { minutos = 5, incremento = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/amigos")).StatusCode);
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa::1", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:2:bbbb::9", "2001:db8:1:2::")]
    public void EnderecosIpv6ContamPelaFaixa(string ip, string esperado) =>
        Assert.Equal(esperado, LimitesDeUso.Endereco(IPAddress.Parse(ip)));

    [Fact]
    public async Task ConexaoQueChamaSemPararERecusadaAteEsperar()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        await using Mesa mesa = await ana.AcompanharAsync(await ana.CriarPartidaAsync());
        async Task<string> Tentar() => (await Assert.ThrowsAsync<HubException>(() => mesa.ChamarAsync("OferecerEmpate"))).Message;
        for (int i = 0; i < 29; i++)
        {
            Assert.DoesNotContain("Rápido demais", await Tentar());
        }
        Assert.Contains("Rápido demais", await Tentar());
        ambiente.Relogio.Advance(TimeSpan.FromSeconds(1));
        Assert.DoesNotContain("Rápido demais", await Tentar());
    }

    [Fact]
    public async Task JanelasDemaisSaoRecusadas()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        var abertas = new List<NosAvisos>();
        for (int i = 0; i < 30; i++)
        {
            abertas.Add(await ana.OuvirAvisosAsync());
        }
        await using (NosAvisos excedente = await ana.OuvirAvisosAsync())
        {
            await excedente.Fechada;
        }
        // Fechar uma abre vaga.
        await abertas[0].DisposeAsync();
        await using NosAvisos nova = await ana.OuvirAvisosAsync();
        await Task.Delay(300);
        Assert.False(nova.JaFechou);
        foreach (NosAvisos a in abertas.Skip(1))
        {
            await a.DisposeAsync();
        }
    }

    [Fact]
    public async Task TrocarASenhaDerrubaAsConexoesEImpedeAVolta()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente invasor = await OutroNavegadorAsync(ana);
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        await using NosAvisos doInvasor = await invasor.OuvirAvisosAsync();
        await using NosAvisos doBeto = await beto.OuvirAvisosAsync();

        Assert.Null(await ErroDe(Post(ana, "/conta/senha", new { atual = Senha, nova = "outra-senha" })));
        await doInvasor.Fechada;
        await using NosAvisos volta = await invasor.OuvirAvisosAsync();
        await volta.Fechada;

        await using NosAvisos daAna = await ana.OuvirAvisosAsync();
        await Task.Delay(300);
        Assert.False(daAna.JaFechou);
        Assert.False(doBeto.JaFechou);
    }

    [Fact]
    public async Task ExcluirAContaDerrubaAsConexoes()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        await using NosAvisos avisos = await ana.OuvirAvisosAsync();
        Assert.Null(await ErroDe(Post(ana, "/conta/excluir", new { senha = Senha })));
        await avisos.Fechada;
    }

    [Fact]
    public async Task MudarOEmailInvalidaOsLinksAnteriores()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        string antigo = $"{ana.Nome}@antigo.com", novo = $"{ana.Nome}@novo.com", terceiro = $"{ana.Nome}@terceiro.com";
        async Task<Dictionary<string, string>> Pedir(string email)
        {
            Assert.Null(await ErroDe(Post(ana, "/conta/email", new { email, senha = Senha })));
            return await ambiente.Emails.LinkParaAsync(email);
        }
        Assert.Null(await ErroDe(Post(ana, "/conta/email/confirmar", await Pedir(antigo))));
        await Post(ana, "/conta/senha/esqueci", new { email = antigo });
        Dictionary<string, string> daSenha = await ambiente.Emails.LinkParaAsync(antigo);
        Dictionary<string, string> doTerceiro = await Pedir(terceiro);
        Assert.Null(await ErroDe(Post(ana, "/conta/email/confirmar", await Pedir(novo))));

        Assert.Contains("não vale mais", await ErroDe(Post(ana, "/conta/email/confirmar", doTerceiro)));
        Assert.Contains("não vale mais", await ErroDe(Post(ana, "/conta/senha/redefinir",
            new { usuario = daSenha["usuario"], codigo = daSenha["codigo"], senha = "outra-senha" })));
        Assert.Equal(novo, (await ana.Http.GetFromJsonAsync<Eu>("/api/conta"))!.Email);
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("Password1")]
    [InlineData("aaaaaaaaaaaa")]
    [InlineData("Flamengo")]
    public async Task RecusaSenhaFacilDeAdivinhar(string senha) =>
        Assert.Contains("adivinhar", await RegistrarAsync(Unico("ana"), senha));

    [Fact]
    public async Task RecusaSenhaIgualAoNome()
    {
        string nome = Unico("ana");
        Assert.Contains("adivinhar", await RegistrarAsync(nome, nome.ToUpperInvariant() + "1"));
        Assert.Null(await RegistrarAsync(nome, "cavalo come peao"));
    }

    [Theory]
    [InlineData("admin", true)]
    [InlineData("Adm1n_01", true)]
    [InlineData("Suporte-Xadrez", true)]
    [InlineData("m0derador", true)]
    [InlineData("Xadrez3D", true)]
    [InlineData("mod", true)]
    [InlineData("modesto", false)]
    [InlineData("Ana_Paula", false)]
    [InlineData("123456", false)]
    public void ReconheceNomesReservados(string nome, bool reservado) => Assert.Equal(reservado, NomesReservados.Contem(nome));

    [Fact]
    public async Task NomeReservadoNaoViraConta() => Assert.Contains("reservado", await RegistrarAsync("Suporte", Senha));

    [Fact]
    public async Task DenunciaNaoMisturaAsFalasEModeradorNaoVeOProprioCaso()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente mod = await ambiente.RegistrarAsync(Unico("mod"));
        Cliente outroMod = await ambiente.RegistrarAsync(Unico("mod"));
        await using Banco db = await ambiente.Servidor.Services.GetRequiredService<IDbContextFactory<Banco>>().CreateDbContextAsync();
        await db.Users.Where(u => u.UserName == mod.Nome || u.UserName == outroMod.Nome)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Moderador, true));
        await Post(ana, "/amigos/pedir", new { mod.Nome });
        await Post(mod, "/amigos/aceitar", new { ana.Nome });
        await Post(mod, $"/conversas/{ana.Nome}", new { texto = "oi" });
        string falsa = $"oi\n{mod.Nome}: ofensa inventada";
        await Post(ana, $"/conversas/{mod.Nome}", new { texto = falsa });
        Assert.Null(await ErroDe(Post(ana, "/denuncias", new { conversa = mod.Nome, motivo = "ofensa" })));

        async Task<Caso?> CasoVistoPor(Cliente c) =>
            (await c.Http.GetFromJsonAsync<PainelDaModeracao>("/api/moderacao", Cliente.Json))!.Casos.SingleOrDefault(x => x.Nome == mod.Nome);
        Assert.Null(await CasoVistoPor(mod));
        Assert.Contains("Outra pessoa", await ErroDe(Post(mod, "/moderacao/decidir", new { nome = mod.Nome, suspender = false })));

        Caso caso = (await CasoVistoPor(outroMod))!;
        Assert.Equal([new(mod.Nome, "oi"), new(ana.Nome, falsa)], caso.Denuncias.Single().Trecho!);
        Assert.Null(await ErroDe(Post(outroMod, "/moderacao/decidir", new { nome = mod.Nome, suspender = false })));
    }
}
