using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Moderacao;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Tests;

public sealed class ModeracaoTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private const string Espanhola = "e2e4 e7e5 g1f3 b8c6 f1b5 a7a6 b5a4 g8f6 e1g1 f8e7 f1e1 b7b5 a4b3 d7d6 c2c3 e8g8 "
        + "h2h3 c6a5 b3c2 c7c5 d2d4 d8c7";

    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private IDbContextFactory<Banco> Fabrica => ambiente.Servidor.Services.GetRequiredService<IDbContextFactory<Banco>>();

    private async Task<Cliente> ModeradorAsync()
    {
        Cliente cliente = await ambiente.RegistrarAsync(Unico("mod"));
        await using Banco db = await Fabrica.CreateDbContextAsync();
        await db.Users.Where(u => u.UserName == cliente.Nome).ExecuteUpdateAsync(s => s.SetProperty(u => u.Moderador, true));
        return cliente;
    }

    private async Task<string> RanqueadaAsync(Cliente brancas, Cliente pretas, string lances)
    {
        var partidas = ambiente.Servidor.Services.GetRequiredService<GerenciadorDePartidas>();
        await using Banco db = await Fabrica.CreateDbContextAsync();
        async Task<string> Id(Cliente c) => (await db.Users.SingleAsync(u => u.UserName == c.Nome)).Id;
        string b = await Id(brancas), p = await Id(pretas);
        string id = await partidas.CriarRanqueadaAsync(b, p, TimeSpan.FromMinutes(5), TimeSpan.Zero);
        await partidas.AlterarAsync(id, (partida, agora) =>
        {
            string[] lista = lances.Split(' ');
            for (int i = 0; i < lista.Length; i++)
            {
                partida.Jogar(i % 2 == 0 ? b : p, lista[i], i, agora);
            }
            partida.Desistir(b, agora);
        });
        return id;
    }

    private static async Task<PainelDaModeracao> PainelAsync(Cliente moderador) =>
        (await moderador.Http.GetFromJsonAsync<PainelDaModeracao>("/api/moderacao", Cliente.Json))!;

    private static Task<HttpResponseMessage> DenunciarAsync(Cliente c, string partida, string motivo = "trapaca") =>
        c.Http.PostAsJsonAsync("/api/denuncias", new { partida, motivo, detalhe = "Jogou rápido demais" });

    [Fact]
    public async Task DaDenunciaASuspensaoEReativacao()
    {
        Cliente moderador = await ModeradorAsync();
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        string id = await RanqueadaAsync(ana, beto, "e2e4 e7e5");

        Assert.Equal(HttpStatusCode.BadRequest, (await DenunciarAsync(moderador, id)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await DenunciarAsync(ana, id)).StatusCode);
        Assert.Contains("já denunciou", await (await DenunciarAsync(ana, id)).Content.ReadAsStringAsync());

        Caso caso = Assert.Single((await PainelAsync(moderador)).Casos, c => c.Nome == beto.Nome);
        Assert.Equal((ana.Nome, id, MotivoDaDenuncia.Trapaca),
            (caso.Denuncias.Single().Autor, caso.Denuncias.Single().Partida, caso.Denuncias.Single().Motivo));

        async Task Decidir(bool suspender, string motivo, HttpStatusCode esperado) => Assert.Equal(esperado,
            (await moderador.Http.PostAsJsonAsync("/api/moderacao/decidir", new { nome = beto.Nome, suspender, motivo })).StatusCode);
        await Decidir(true, " ", HttpStatusCode.BadRequest);
        await Decidir(true, "Uso de programa", HttpStatusCode.NoContent);

        PainelDaModeracao painel = await PainelAsync(moderador);
        Assert.DoesNotContain(painel.Casos, c => c.Nome == beto.Nome);
        Assert.Contains(painel.Suspensos, s => s.Nome == beto.Nome && s.Motivo == "Uso de programa");

        // Não joga, mas ainda entra na conta e vê o motivo.
        Assert.Equal("Uso de programa", (await beto.Http.GetFromJsonAsync<Eu>("/api/conta"))!.Suspensao);
        Assert.Contains("suspensa", (await Assert.ThrowsAsync<HubException>(() => beto.ProcurarAsync(5, 0))).Message);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await beto.Http.PostAsJsonAsync("/api/partidas", new { minutos = 5, incremento = 0 })).StatusCode);

        await moderador.Http.PostAsJsonAsync("/api/moderacao/reativar", new { nome = beto.Nome });
        await using NaFila fila = await beto.ProcurarAsync(5, 0);
    }

    [Fact]
    public async Task SoAModeracaoVeOPainel()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Assert.Equal(HttpStatusCode.NotFound, (await ana.Http.GetAsync("/api/moderacao")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ana.Http.PostAsJsonAsync("/api/moderacao/decidir",
            new { nome = ana.Nome, suspender = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await new Cliente(ambiente, "x").Http.GetAsync("/api/moderacao")).StatusCode);
    }

    [Fact]
    public async Task AnaliseSuspeitaViraCasoAteSerArquivada()
    {
        Cliente moderador = await ModeradorAsync();
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        for (int i = 0; i < 5; i++)
        {
            string id = await RanqueadaAsync(ana, beto, "e2e4 e7e5");
            await using Banco db = await Fabrica.CreateDbContextAsync();
            db.Analises.Add(Analise.De(id, new Precisao(30, 1500, 12), new Precisao(30, 150, 27), ambiente.Relogio.GetUtcNow()));
            await db.SaveChangesAsync();
        }

        PainelDaModeracao painel = await PainelAsync(moderador);
        Caso caso = Assert.Single(painel.Casos, c => c.Nome == beto.Nome);
        Assert.Equal((true, 5, 150, 5.0, 0.9), (caso.Suspeita, caso.Analise!.Partidas, caso.Analise.Lances, caso.Analise.PerdaMedia, caso.Analise.Acerto));
        Assert.DoesNotContain(painel.Casos, c => c.Nome == ana.Nome);

        ambiente.Relogio.Advance(TimeSpan.FromSeconds(1));
        await moderador.Http.PostAsJsonAsync("/api/moderacao/decidir", new { nome = beto.Nome, suspender = false });
        Assert.DoesNotContain((await PainelAsync(moderador)).Casos, c => c.Nome == beto.Nome);
    }

    [Fact]
    public void MedeSoOsLancesQueDizemAlgo()
    {
        string[] lances = Espanhola.Split(' ');
        var avaliacoes = Enumerable.Repeat(new Avaliacao("a2a3", 0), lances.Length + 1).ToArray();
        avaliacoes[16] = new Avaliacao("h2h3", 30);   // brancas: acerto
        avaliacoes[17] = new Avaliacao("c8b7", -30);  // pretas: perdem 80
        avaliacoes[18] = new Avaliacao("d2d4", 110);  // brancas: perdem 10
        avaliacoes[19] = new Avaliacao("c7c5", -100); // pretas: acerto
        avaliacoes[20] = new Avaliacao("d2d4", 900);  // já decidida
        avaliacoes[21] = new Avaliacao("d8c7", -900); // já decidida
        var (brancas, pretas) = AnalisadorDePartidas.Medir(lances, avaliacoes);
        Assert.Equal(new Precisao(2, 10, 1), brancas);
        Assert.Equal(new Precisao(2, 80, 1), pretas);
    }

    [Theory]
    [InlineData("info depth 12 seldepth 18 multipv 1 score cp -35 nodes 1 pv e2e4", -35)]
    [InlineData("info depth 3 score mate 2 pv e2e4", MotorUci.PontosDeMate)]
    [InlineData("info depth 3 score mate -1", -MotorUci.PontosDeMate)]
    [InlineData("info depth 0 score mate 0", -MotorUci.PontosDeMate)]
    [InlineData("info string score cp", null)]
    [InlineData("bestmove e2e4", null)]
    public void LePontosDoMotor(string linha, int? esperado) => Assert.Equal(esperado, MotorUci.LerPontos(linha));

    /// <summary>Usa o Stockfish do site no Node.js, que já é necessário para o xadrez-web.</summary>
    [Fact]
    public async Task AnalisaPartidasComOStockfish()
    {
        DirectoryInfo raiz = new(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(raiz.FullName, "xadrez-console.sln")))
        {
            raiz = raiz.Parent!;
        }
        // Fora de xadrez-web, cujo package.json faria o Node tratar o arquivo como módulo ES.
        DirectoryInfo pasta = Directory.CreateTempSubdirectory("xadrez-motor");
        try
        {
            foreach (string arquivo in new[] { "stockfish-19-lite-single.js", "stockfish-19-lite-single.wasm" })
            {
                File.Copy(Path.Combine(raiz.FullName, "xadrez-web", "public", "stockfish", arquivo), Path.Combine(pasta.FullName, arquivo));
            }
            Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
            Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
            // As brancas entregam a dama no fim.
            string longa = await RanqueadaAsync(ana, beto, $"{Espanhola} d1d3 c5c4 d3c4 c7c4");
            string curta = await RanqueadaAsync(ana, beto, "e2e4 e7e5");

            var analisador = new AnalisadorDePartidas(Fabrica, new OpcoesDeAnalise
            {
                Comando = "node",
                Argumentos = [Path.Combine(pasta.FullName, "stockfish-19-lite-single.js")],
                Profundidade = 8
            }, ambiente.Relogio, NullLogger<AnalisadorDePartidas>.Instance);
            Assert.True(await analisador.AnalisarPendentesAsync(CancellationToken.None) >= 2);
            Assert.Equal(0, await analisador.AnalisarPendentesAsync(CancellationToken.None));

            await using Banco db = await Fabrica.CreateDbContextAsync();
            Analise analise = await db.Analises.SingleAsync(a => a.PartidaId == longa);
            Assert.InRange(analise.BrancasLances, 3, 5);
            Assert.True(analise.BrancasPerda > 300 && analise.BrancasPerda > 2 * analise.PretasPerda,
                $"brancas {analise.BrancasPerda}, pretas {analise.PretasPerda}");
            Assert.Equal(0, (await db.Analises.SingleAsync(a => a.PartidaId == curta)).BrancasLances);
        }
        finally
        {
            pasta.Delete(recursive: true);
        }
    }
}
