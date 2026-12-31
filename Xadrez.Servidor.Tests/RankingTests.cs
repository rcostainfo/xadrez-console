using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Tests;

public sealed class RankingTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private async Task<string> EncontrarAsync(NaFila a, NaFila b)
    {
        for (int i = 0; i < 20 && !(a.Encontrada.IsCompleted && b.Encontrada.IsCompleted); i++)
        {
            ambiente.Relogio.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(Task.WhenAll(a.Encontrada, b.Encontrada), Task.Delay(100));
        }
        Assert.Equal(await a.Encontrada.WaitAsync(TimeSpan.FromSeconds(5)), await b.Encontrada);
        return await a.Encontrada;
    }

    private async Task<Perfil> PerfilAsync(string nome) =>
        (await new Cliente(ambiente, "x").Http.GetFromJsonAsync<Perfil>($"/api/jogadores/{nome}", Cliente.Json))!;

    [Fact]
    public async Task DaFilaAoRating()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        await using NaFila filaDaAna = await ana.ProcurarAsync(3, 2);
        await using NaFila filaDoBeto = await beto.ProcurarAsync(3, 2);
        string id = await EncontrarAsync(filaDaAna, filaDoBeto);

        await using Mesa daAna = await ana.AcompanharAsync(id);
        await using Mesa doBeto = await beto.AcompanharAsync(id);
        EstadoPublico inicio = await daAna.EsperarAsync(_ => true);
        Assert.Equal((StatusDaPartida.EmAndamento, true, Categoria.Blitz), (inicio.Status, inicio.Ranqueada, inicio.Categoria));
        Assert.Equal((1500, null), (inicio.Brancas!.Rating, inicio.Brancas.Variacao));

        // Quem está jogando não entra na fila de novo.
        await Assert.ThrowsAsync<HubException>(() => ana.ProcurarAsync(3, 2));

        bool anaDeBrancas = inicio.Brancas.Nome == ana.Nome;
        var (brancas, pretas) = anaDeBrancas ? (daAna, doBeto) : (doBeto, daAna);
        await brancas.JogarAsync("f2f3", 0);
        await pretas.JogarAsync("e7e5", 1);
        await brancas.JogarAsync("g2g4", 2);

        // A partida só fica disponível para análise depois de terminar, e então para qualquer um.
        HttpClient visitante = new Cliente(ambiente, "x").Http;
        Assert.Equal(HttpStatusCode.NotFound, (await ana.Http.GetAsync($"/api/partidas/{id}")).StatusCode);
        await pretas.JogarAsync("d8h4", 3);

        EstadoPublico fim = await daAna.EsperarAsync(e => e.Status == StatusDaPartida.Terminada);
        EstadoPublico lida = (await visitante.GetFromJsonAsync<EstadoPublico>($"/api/partidas/{id}", Cliente.Json))!;
        Assert.Equal(["f2f3", "e7e5", "g2g4", "d8h4"], lida.Lances);
        Assert.Equal(fim.Brancas!.Nome, lida.Brancas!.Nome);
        Assert.True(fim.Pretas!.Variacao > 0);
        Assert.Equal(-fim.Pretas.Variacao, fim.Brancas!.Variacao);

        Perfil vencedor = await PerfilAsync(fim.Pretas.Nome);
        RatingPublico rating = Assert.Single(vencedor.Ratings);
        Assert.Equal((Categoria.Blitz, 1500 + fim.Pretas.Variacao, true, 1, 0),
            (rating.Categoria, rating.Valor, rating.Provisorio, rating.Vitorias, rating.Derrotas));
        PartidaDoPerfil jogada = Assert.Single(vencedor.Partidas);
        Assert.Equal((fim.Brancas.Nome, Cor.Preta, fim.Pretas.Variacao), (jogada.Adversario, jogada.Cor, jogada.Variacao));
    }

    [Fact]
    public async Task PartidaDeConviteNaoMexeNoRating()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        string id = await ana.CriarPartidaAsync();
        await using Mesa daAna = await ana.AcompanharAsync(id);
        await using Mesa doBeto = await beto.AcompanharAsync(id);
        await doBeto.ChamarAsync("Entrar");
        await daAna.JogarAsync("e2e4", 0);
        await doBeto.JogarAsync("e7e5", 1);
        await daAna.ChamarAsync("Desistir");

        Perfil perfil = await PerfilAsync(beto.Nome);
        Assert.Empty(perfil.Ratings);
        Assert.Null(Assert.Single(perfil.Partidas).Variacao);
    }

    [Fact]
    public async Task RanqueadaAbandonadaAntesDoComecoNaoMexeNoRating()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        await using NaFila a = await ana.ProcurarAsync(10, 0);
        await using NaFila b = await beto.ProcurarAsync(10, 0);
        string id = await EncontrarAsync(a, b);

        // Ninguém abre a partida: o alarme precisa existir mesmo assim.
        ambiente.Relogio.Advance(TimeSpan.FromMinutes(3));
        await using Mesa mesa = await ana.AcompanharAsync(id);
        await mesa.EsperarAsync(e => e.Status == StatusDaPartida.Cancelada);
        Assert.Empty((await PerfilAsync(ana.Nome)).Ratings);
    }

    [Fact]
    public async Task FilaRecusaRitmoForaDaListaEAvisaAJanelaSubstituida()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        await Assert.ThrowsAsync<HubException>(() => ana.ProcurarAsync(7, 7));

        await using NaFila primeira = await ana.ProcurarAsync(1, 0);
        await using NaFila segunda = await ana.ProcurarAsync(1, 0);
        await primeira.Substituida.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(segunda.Substituida.IsCompleted);
    }

    [Fact]
    public async Task PartidasTerminandoAoMesmoTempoContamUmaVezCadaEFormamORanking()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        var partidas = ambiente.Servidor.Services.GetRequiredService<GerenciadorDePartidas>();
        await using Banco db = await ambiente.Servidor.Services
            .GetRequiredService<IDbContextFactory<Banco>>().CreateDbContextAsync();
        async Task<string> Id(Cliente c) => (await db.Users.SingleAsync(u => u.UserName == c.Nome)).Id;
        string anaId = await Id(ana);
        string betoId = await Id(beto);

        // Ana vence 30 e perde 10, trocando de cor, com todas terminando em paralelo.
        const int total = 40;
        await Parallel.ForAsync(0, total, new ParallelOptions { MaxDegreeOfParallelism = 10 }, async (i, _) =>
        {
            var (brancas, pretas) = i % 2 == 0 ? (anaId, betoId) : (betoId, anaId);
            string id = await partidas.CriarRanqueadaAsync(brancas, pretas, TimeSpan.FromMinutes(1), TimeSpan.Zero);
            await partidas.AlterarAsync(id, (p, agora) =>
            {
                p.Jogar(brancas, "e2e4", 0, agora);
                p.Jogar(pretas, "e7e5", 1, agora);
                p.Desistir(i % 4 == 0 ? anaId : betoId, agora);
            });
        });

        RatingPublico daAna = Assert.Single((await PerfilAsync(ana.Nome)).Ratings);
        RatingPublico doBeto = Assert.Single((await PerfilAsync(beto.Nome)).Ratings);
        Assert.Equal((30, 10), (daAna.Vitorias, daAna.Derrotas));
        Assert.Equal((10, 30), (doBeto.Vitorias, doBeto.Derrotas));
        Assert.False(daAna.Provisorio);

        // A soma das variações gravadas nas partidas explica exatamente o rating final.
        int soma = await db.Partidas.Where(p => p.Ranqueada && (p.BrancasId == anaId || p.PretasId == anaId))
            .SumAsync(p => p.BrancasId == anaId ? p.VariacaoBrancas!.Value : p.VariacaoPretas!.Value);
        Assert.Equal(1500 + soma, daAna.Valor);

        var tabela = await ana.Http.GetFromJsonAsync<List<LinhaDoRanking>>("/api/ranking/bullet", Cliente.Json);
        Assert.Equal([ana.Nome, beto.Nome], tabela!.Select(l => l.Nome));
        Assert.Empty((await ana.Http.GetFromJsonAsync<List<LinhaDoRanking>>("/api/ranking/rapida", Cliente.Json))!);
    }

    [Theory]
    [InlineData("/api/ranking/correspondencia")]
    [InlineData("/api/ranking/7")]
    [InlineData("/api/jogadores/ninguem")]
    public async Task EnderecoDesconhecidoDa404(string endereco) =>
        Assert.Equal(HttpStatusCode.NotFound, (await new Cliente(ambiente, "x").Http.GetAsync(endereco)).StatusCode);
}
