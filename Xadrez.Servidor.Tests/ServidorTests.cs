using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Xadrez.Core;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Tests;

public sealed class ServidorTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private async Task<(Cliente Ana, Cliente Beto, Mesa DaAna, Mesa DoBeto, string Id)> IniciarAsync(string lances = "")
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        string id = await ana.CriarPartidaAsync();
        Mesa daAna = await ana.AcompanharAsync(id);
        Mesa doBeto = await beto.AcompanharAsync(id);
        await doBeto.ChamarAsync("Entrar");

        string[] lista = lances.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lista.Length; i++)
        {
            await (i % 2 == 0 ? daAna : doBeto).JogarAsync(lista[i], i);
        }
        return (ana, beto, daAna, doBeto, id);
    }

    [Fact]
    public async Task ContaRegistraEntraESai()
    {
        string nome = Unico("caio");
        Cliente cliente = await ambiente.RegistrarAsync(nome);
        Assert.Contains(nome, await cliente.Http.GetStringAsync("/api/conta"));

        await cliente.Http.PostAsync("/api/conta/sair", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.Http.GetAsync("/api/conta")).StatusCode);

        async Task<HttpStatusCode> Entrar(string senha) =>
            (await cliente.Http.PostAsJsonAsync("/api/conta/entrar", new { nome = nome.ToUpperInvariant(), senha })).StatusCode;
        Assert.Equal(HttpStatusCode.BadRequest, await Entrar("senha-errada"));
        Assert.Equal(HttpStatusCode.OK, await Entrar("senha-segura"));
        Assert.Contains(nome, await cliente.Http.GetStringAsync("/api/conta"));
    }

    [Theory]
    [InlineData("ab", "senha-segura", "3 a 20")]
    [InlineData("joão", "senha-segura", "3 a 20")]
    [InlineData("nome com espaco", "senha-segura", "3 a 20")]
    [InlineData("valido", "curta", "8 caracteres")]
    [InlineData(null, null, "")]
    public async Task RegistroInvalidoExplicaOProblema(string? nome, string? senha, string trecho)
    {
        var cliente = new Cliente(ambiente, "x");
        var resposta = await cliente.Http.PostAsJsonAsync("/api/conta/registrar", new { nome, senha });
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(trecho, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task NomeNaoSeRepeteNemMudandoMaiusculas()
    {
        string nome = Unico("dora");
        await ambiente.RegistrarAsync(nome);
        var resposta = await new Cliente(ambiente, "x").Http.PostAsJsonAsync("/api/conta/registrar",
            new { nome = nome.ToUpperInvariant(), senha = "senha-segura" });
        Assert.Contains("em uso", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SemContaNaoCriaNemAcompanha()
    {
        var anonimo = new Cliente(ambiente, "x");
        var resposta = await anonimo.Http.PostAsJsonAsync("/api/partidas", new { minutos = 5, incremento = 0 });
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        await Assert.ThrowsAnyAsync<Exception>(() => anonimo.AcompanharAsync("qualquer"));
    }

    [Fact]
    public async Task PartidaCompletaAteOMate()
    {
        var (ana, _, daAna, doBeto, id) = await IniciarAsync("f2f3 e7e5 g2g4 d8h4");
        foreach (Mesa mesa in new[] { daAna, doBeto })
        {
            EstadoPublico fim = await mesa.EsperarAsync(e => e.Status == StatusDaPartida.Terminada);
            Assert.Equal((Resultado.VitoriaDasPretas, MotivoDoFim.Xequemate), (fim.Resultado, fim.Motivo));
            Assert.Equal(["f2f3", "e7e5", "g2g4", "d8h4"], fim.Lances);
        }

        var lista = await ana.Http.GetFromJsonAsync<List<ResumoDaPartida>>("/api/partidas", Cliente.Json);
        ResumoDaPartida resumo = Assert.Single(lista!);
        Assert.Equal((id, Cor.Branca, Resultado.VitoriaDasPretas), (resumo.Id, resumo.MinhaCor, resumo.Resultado));
    }

    [Fact]
    public async Task ServidorRecusaLanceIlegalForaDaVezEDeEspectador()
    {
        var (_, _, daAna, doBeto, id) = await IniciarAsync("e2e4");
        var erro = await Assert.ThrowsAsync<HubException>(() => doBeto.JogarAsync("e7e4", 1));
        Assert.Contains("destino", erro.Message);
        await Assert.ThrowsAsync<HubException>(() => daAna.JogarAsync("d2d4", 1));

        Mesa espectador = await (await ambiente.RegistrarAsync(Unico("eva"))).AcompanharAsync(id);
        Assert.Equal(["e2e4"], (await espectador.EsperarAsync(_ => true)).Lances);
        await Assert.ThrowsAsync<HubException>(() => espectador.JogarAsync("e7e5", 1));
        await Assert.ThrowsAsync<HubException>(() => espectador.ChamarAsync("Desistir"));
        await Assert.ThrowsAsync<HubException>(() => espectador.ChamarAsync("Entrar"));
    }

    [Fact]
    public async Task QuemReconectaRecebeAPartidaEmDia()
    {
        var (_, beto, daAna, doBeto, id) = await IniciarAsync("e2e4 e7e5");
        await doBeto.DisposeAsync();
        await daAna.EsperarAsync(e => e.Pretas is { Conectado: false });
        await daAna.JogarAsync("g1f3", 2);

        Mesa volta = await beto.AcompanharAsync(id);
        Assert.Equal(["e2e4", "e7e5", "g1f3"], (await volta.EsperarAsync(_ => true)).Lances);
        await daAna.EsperarAsync(e => e.Pretas is { Conectado: true });
        await volta.JogarAsync("b8c6", 3);
        await daAna.EsperarAsync(e => e.Lances.Count == 4);
    }

    [Fact]
    public async Task ConvitesAbertosTemLimiteEPodemSerCancelados()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        string id = "";
        for (int i = 0; i < 5; i++)
        {
            id = await ana.CriarPartidaAsync(cor: null);
        }
        await Assert.ThrowsAsync<HttpRequestException>(() => ana.CriarPartidaAsync());

        Mesa mesa = await ana.AcompanharAsync(id);
        await mesa.ChamarAsync("CancelarConvite");
        await mesa.EsperarAsync(e => e.Status == StatusDaPartida.Cancelada);
        await ana.CriarPartidaAsync();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(181, 0)]
    [InlineData(5, 61)]
    public async Task RitmoForaDosLimitesEhRecusado(int minutos, int incremento)
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        var resposta = await ana.Http.PostAsJsonAsync("/api/partidas", new { minutos, incremento });
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task PartidaInexistenteDaErroClaro()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        var erro = await Assert.ThrowsAsync<HubException>(() => ana.AcompanharAsync("naoexiste"));
        Assert.Contains("não encontrada", erro.Message);
    }
}

/// <summary>Mexem no relógio ou reiniciam o servidor, por isso usam um ambiente só seu.</summary>
public sealed class TempoEReinicioTests : IAsyncLifetime
{
    private readonly Ambiente _ambiente = new();

    public Task InitializeAsync() => _ambiente.InitializeAsync();
    public Task DisposeAsync() => _ambiente.DisposeAsync();

    [Fact]
    public async Task TempoAcabaSozinhoEPartidaSobreviveAoReinicio()
    {
        Cliente ana = await _ambiente.RegistrarAsync("ana");
        Cliente beto = await _ambiente.RegistrarAsync("beto");
        string id = await ana.CriarPartidaAsync(minutos: 1);
        await using (Mesa daAna = await ana.AcompanharAsync(id))
        await using (Mesa doBeto = await beto.AcompanharAsync(id))
        {
            await doBeto.ChamarAsync("Entrar");
            await daAna.JogarAsync("e2e4", 0);
            await doBeto.JogarAsync("e7e5", 1);
            _ambiente.Relogio.Advance(TimeSpan.FromSeconds(20));
            await daAna.JogarAsync("g1f3", 2);
        }

        await _ambiente.ReiniciarServidorAsync();
        _ambiente.Relogio.Advance(TimeSpan.FromSeconds(30));

        await using Mesa volta = await beto.AcompanharAsync(id);
        EstadoPublico estado = await volta.EsperarAsync(_ => true);
        Assert.Equal(["e2e4", "e7e5", "g1f3"], estado.Lances);
        Assert.Equal((40_000, 30_000), (estado.BrancasMs, estado.PretasMs));

        // Ninguém joga: o alarme do servidor encerra a partida.
        _ambiente.Relogio.Advance(TimeSpan.FromSeconds(31));
        EstadoPublico fim = await volta.EsperarAsync(e => e.Status == StatusDaPartida.Terminada);
        Assert.Equal((Resultado.VitoriaDasBrancas, MotivoDoFim.TempoEsgotado), (fim.Resultado, fim.Motivo));
        Assert.Equal(0, fim.PretasMs);
    }
}
