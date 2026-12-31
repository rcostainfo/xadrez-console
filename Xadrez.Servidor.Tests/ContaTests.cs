using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Xadrez.Servidor.Contas;

namespace Xadrez.Servidor.Tests;

public sealed class ContaTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private static async Task<string?> ErroDe(Task<HttpResponseMessage> pedido)
    {
        HttpResponseMessage resposta = await pedido;
        return resposta.IsSuccessStatusCode ? null : await resposta.Content.ReadAsStringAsync();
    }

    private static Task<HttpResponseMessage> Post(Cliente c, string caminho, object corpo) =>
        c.Http.PostAsJsonAsync($"/api/conta{caminho}", corpo);

    private async Task<(Cliente Cliente, string Email)> ComEmailAsync()
    {
        Cliente cliente = await ambiente.RegistrarAsync(Unico("ana"));
        string email = $"{cliente.Nome}@exemplo.com";
        Assert.Null(await ErroDe(Post(cliente, "/email", new { email, senha = "senha-segura" })));
        Assert.Null(await ErroDe(Post(new Cliente(ambiente, "x"), "/email/confirmar", await ambiente.Emails.LinkParaAsync(email))));
        return (cliente, email);
    }

    [Fact]
    public async Task EmailSoValeDepoisDeConfirmado()
    {
        var cliente = new Cliente(ambiente, Unico("ana"));
        string email = $"{cliente.Nome}@exemplo.com";
        await Post(cliente, "/registrar", new { nome = cliente.Nome, senha = "senha-segura", email });
        Dictionary<string, string> link = await ambiente.Emails.LinkParaAsync(email);

        Assert.Null((await cliente.Http.GetFromJsonAsync<Eu>("/api/conta"))!.Email);
        Assert.Contains("não vale mais", await ErroDe(Post(cliente, "/email/confirmar",
            new { usuario = link["usuario"], email = "outro@exemplo.com", codigo = link["codigo"] })));
        Assert.Null(await ErroDe(Post(cliente, "/email/confirmar", link)));
        // A sessão aberta continua valendo.
        Assert.Equal(email, (await cliente.Http.GetFromJsonAsync<Eu>("/api/conta"))!.Email);
    }

    [Fact]
    public async Task RecuperaASenhaUmaVezPorLink()
    {
        var (cliente, email) = await ComEmailAsync();
        var visitante = new Cliente(ambiente, "x");
        await Post(visitante, "/senha/esqueci", new { email = email.ToUpperInvariant() });
        Dictionary<string, string> link = await ambiente.Emails.LinkParaAsync(email);

        Assert.Contains("8 caracteres", await ErroDe(Post(visitante, "/senha/redefinir",
            new { usuario = link["usuario"], codigo = link["codigo"], senha = "curta" })));
        var nova = new { usuario = link["usuario"], codigo = link["codigo"], senha = "outra-senha" };
        Assert.Null(await ErroDe(Post(visitante, "/senha/redefinir", nova)));
        Assert.Contains("não vale mais", await ErroDe(Post(visitante, "/senha/redefinir", nova)));

        Assert.NotNull(await ErroDe(Post(visitante, "/entrar", new { nome = cliente.Nome, senha = "senha-segura" })));
        Assert.Null(await ErroDe(Post(visitante, "/entrar", new { nome = cliente.Nome, senha = "outra-senha" })));
    }

    [Fact]
    public async Task EsqueciASenhaNaoRevelaQuemTemConta()
    {
        await ambiente.RegistrarAsync(Unico("ana"));
        foreach (string? email in new[] { "ninguem@exemplo.com", "", null })
        {
            HttpResponseMessage resposta = await Post(new Cliente(ambiente, "x"), "/senha/esqueci", new { email });
            Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        }
        await Task.Delay(200);
        Assert.True(ambiente.Emails.Vazia);
    }

    [Theory]
    [InlineData("sem-arroba")]
    [InlineData("Ana <ana@exemplo.com>")]
    [InlineData("ana@exemplo.com\r\nBcc: todos@exemplo.com")]
    [InlineData("ana@localhost")]
    public async Task RecusaEmailInvalido(string email)
    {
        Cliente cliente = await ambiente.RegistrarAsync(Unico("ana"));
        Assert.Contains("Confira", await ErroDe(Post(cliente, "/email", new { email, senha = "senha-segura" })));
    }

    [Fact]
    public async Task TrocaASenhaSabendoAAtual()
    {
        Cliente cliente = await ambiente.RegistrarAsync(Unico("ana"));
        Assert.Contains("incorreta", await ErroDe(Post(cliente, "/senha", new { atual = "errada", nova = "outra-senha" })));
        Assert.Null(await ErroDe(Post(cliente, "/senha", new { atual = "senha-segura", nova = "outra-senha" })));
        Assert.Equal(HttpStatusCode.OK, (await cliente.Http.GetAsync("/api/conta")).StatusCode);
        Assert.Null(await ErroDe(Post(new Cliente(ambiente, "x"), "/entrar", new { nome = cliente.Nome, senha = "outra-senha" })));
    }

    [Fact]
    public async Task ExcluirApagaOsDadosEMantemAPartidaDoAdversario()
    {
        var (ana, email) = await ComEmailAsync();
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        string id = await ana.CriarPartidaAsync();
        await using Mesa daAna = await ana.AcompanharAsync(id);
        await using Mesa doBeto = await beto.AcompanharAsync(id);
        await doBeto.ChamarAsync("Entrar");
        await daAna.JogarAsync("e2e4", 0);
        await doBeto.JogarAsync("e7e5", 1);

        string dados = await ana.Http.GetStringAsync("/api/conta/dados");
        Assert.Contains(email, dados);
        Assert.Contains("e2e4 e7e5", dados);

        Assert.Contains("em andamento", await ErroDe(Post(ana, "/excluir", new { senha = "senha-segura" })));
        await daAna.ChamarAsync("Desistir");
        string convite = await ana.CriarPartidaAsync();
        Assert.Contains("incorreta", await ErroDe(Post(ana, "/excluir", new { senha = "errada" })));
        Assert.Null(await ErroDe(Post(ana, "/excluir", new { senha = "senha-segura" })));

        Assert.Equal(HttpStatusCode.Unauthorized, (await ana.Http.GetAsync("/api/conta")).StatusCode);
        Assert.NotNull(await ErroDe(Post(ana, "/entrar", new { nome = ana.Nome, senha = "senha-segura" })));
        Assert.Equal(HttpStatusCode.NotFound, (await beto.Http.GetAsync($"/api/jogadores/{ana.Nome}")).StatusCode);
        string perfil = await beto.Http.GetStringAsync($"/api/jogadores/{beto.Nome}");
        Assert.DoesNotContain(ana.Nome, perfil);
        Assert.Contains(Usuario.PrefixoDeExcluido, perfil);
        await using Mesa doConvite = await beto.AcompanharAsync(convite);
        await Assert.ThrowsAsync<HubException>(() => doConvite.ChamarAsync("Entrar"));

        // O nome volta a ficar livre, mas ninguém imita uma conta excluída.
        Assert.Null(await ErroDe(Post(new Cliente(ambiente, "x"), "/registrar", new { nome = ana.Nome, senha = "senha-segura" })));
        Assert.NotNull(await ErroDe(Post(new Cliente(ambiente, "x"), "/registrar", new { nome = "Excluido-ana", senha = "senha-segura" })));
    }

    [Theory]
    [InlineData("/email")]
    [InlineData("/senha")]
    [InlineData("/excluir")]
    public async Task MudancasExigemLogin(string caminho) => Assert.Equal(HttpStatusCode.Unauthorized,
        (await Post(new Cliente(ambiente, "x"), caminho, new { senha = "x" })).StatusCode);

    [Fact]
    public async Task ServidorRespondeSaudeECabecalhos()
    {
        HttpResponseMessage saude = await new Cliente(ambiente, "x").Http.GetAsync("/saude");
        Assert.Equal("Healthy", await saude.Content.ReadAsStringAsync());
        Assert.Contains("frame-ancestors 'none'", saude.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal(HttpStatusCode.NotFound, (await new Cliente(ambiente, "x").Http.GetAsync("/api/nada")).StatusCode);
    }
}
