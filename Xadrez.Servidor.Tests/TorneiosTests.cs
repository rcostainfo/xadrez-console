using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Torneios;

namespace Xadrez.Servidor.Tests;

public sealed class PareamentoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 31, 20, 0, 0, TimeSpan.Zero);

    private static Esperando Jogador(string id, int pontos, int esperaS = 1, string? ultimo = null, Cor? cor = null) =>
        new(id, pontos, 1500, Agora.AddSeconds(-esperaS), ultimo, cor);

    private static string[] Pares(params Esperando[] jogadores) =>
        [.. Pareamento.Formar(jogadores, Agora).Select(p => string.Concat(new[] { p.Brancas, p.Pretas }.Order())).Order()];

    [Fact]
    public void JuntaQuemEstaPertoNaClassificacao() =>
        Assert.Equal(["ab", "cd"], Pares(Jogador("a", 8), Jogador("c", 2), Jogador("b", 6), Jogador("d", 0)));

    [Fact]
    public void QuemEsperaMaisNaoFicaDeFora() =>
        Assert.Equal(["bc"], Pares(Jogador("a", 8), Jogador("b", 6), Jogador("c", 0, esperaS: 9)));

    [Fact]
    public void SoRepeteAdversarioDepoisDeEsperar()
    {
        Assert.Empty(Pares(Jogador("a", 2, 9, "b"), Jogador("b", 0, 20, "a")));
        Assert.Equal(["ab"], Pares(Jogador("a", 2, 10, "b"), Jogador("b", 0, 20, "a")));
        Assert.Equal(["ac"], Pares(Jogador("a", 2, 3, "b"), Jogador("b", 2, 2, "a"), Jogador("c", 0)));
    }

    [Fact]
    public void AlternaAsCores()
    {
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(("b", "a"), Assert.Single(Pareamento.Formar(
                [Jogador("a", 0, cor: Cor.Branca), Jogador("b", 0, cor: Cor.Preta)], Agora)));
            Assert.Equal(("b", "a"), Assert.Single(Pareamento.Formar([Jogador("a", 0, cor: Cor.Branca), Jogador("b", 0)], Agora)));
        }
    }
}

public sealed class TorneiosTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private async Task<Cliente> ModeradorAsync()
    {
        Cliente cliente = await ambiente.RegistrarAsync(Unico("mod"));
        await using Banco db = await ambiente.Servidor.Services.GetRequiredService<IDbContextFactory<Banco>>().CreateDbContextAsync();
        await db.Users.Where(u => u.UserName == cliente.Nome).ExecuteUpdateAsync(s => s.SetProperty(u => u.Moderador, true));
        return cliente;
    }

    private Task<HttpResponseMessage> CriarAsync(Cliente cliente, string nome = "Arena de teste", int minutos = 5,
        int comecaEmMinutos = 10, int duracao = 30) =>
        cliente.Http.PostAsJsonAsync("/api/moderacao/torneios", new
        {
            nome,
            minutos,
            incremento = 0,
            comecaEm = ambiente.Relogio.GetUtcNow().AddMinutes(comecaEmMinutos).ToOffset(TimeSpan.FromHours(-3)),
            duracao
        });

    private async Task<int> TorneioAsync()
    {
        HttpResponseMessage resposta = await CriarAsync(await ModeradorAsync());
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<TorneioCriado>(Cliente.Json))!.Id;
    }

    private async Task<Cliente> InscritoAsync(int id, string prefixo)
    {
        Cliente cliente = await ambiente.RegistrarAsync(Unico(prefixo));
        (await PostarAsync(cliente, id, "entrar")).EnsureSuccessStatusCode();
        return cliente;
    }

    private static Task<HttpResponseMessage> PostarAsync(Cliente cliente, int id, string acao) =>
        cliente.Http.PostAsJsonAsync($"/api/torneios/{id}/{acao}", new { });

    private static async Task<TorneioPublico> VerAsync(Cliente cliente, int id) =>
        (await cliente.Http.GetFromJsonAsync<TorneioPublico>($"/api/torneios/{id}", Cliente.Json))!;

    private static async Task<string?> ErroDe(Task<HttpResponseMessage> pedido) =>
        (await (await pedido).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();

    /// <summary>O pareamento roda a cada segundo do relógio de teste.</summary>
    private async Task PassarAteAsync(Func<bool> condicao, int maximoDeSegundos = 30)
    {
        for (int i = 0; i < maximoDeSegundos; i++)
        {
            ambiente.Relogio.Advance(TimeSpan.FromSeconds(1));
            for (int j = 0; j < 20; j++)
            {
                if (condicao())
                {
                    return;
                }
                await Task.Delay(10);
            }
        }
        Assert.Fail("Não aconteceu a tempo.");
    }

    private static async Task<EstadoPublico> JogarAsync(string id, Cliente[] jogadores, string lances)
    {
        await using Mesa a = await jogadores[0].AcompanharAsync(id);
        await using Mesa b = await jogadores[1].AcompanharAsync(id);
        EstadoPublico estado = await a.EsperarAsync(_ => true);
        var (brancas, pretas) = estado.Brancas!.Nome == jogadores[0].Nome ? (a, b) : (b, a);
        string[] lista = lances.Split(' ');
        for (int i = 0; i < lista.Length; i++)
        {
            await (i % 2 == 0 ? brancas : pretas).JogarAsync(lista[i], i);
        }
        return await a.EsperarAsync(e => e.Status == StatusDaPartida.Terminada && e.Pretas!.Variacao != null);
    }

    [Fact]
    public async Task SoAModeracaoCriaECancela()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente moderador = await ModeradorAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await CriarAsync(ana)).StatusCode);
        Assert.Contains("nome", await ErroDe(CriarAsync(moderador, nome: " a ")));
        Assert.Contains("ritmo", await ErroDe(CriarAsync(moderador, minutos: 7)));
        Assert.Contains("futuro", await ErroDe(CriarAsync(moderador, comecaEmMinutos: -1)));
        Assert.Contains("durar", await ErroDe(CriarAsync(moderador, duracao: 5)));

        int id = await TorneioAsync();
        (await PostarAsync(ana, id, "entrar")).EnsureSuccessStatusCode();
        (await PostarAsync(ana, id, "entrar")).EnsureSuccessStatusCode();
        TorneioPublico torneio = await VerAsync(ana, id);
        Assert.Equal((FaseDoTorneio.Agendado, true, ana.Nome), (torneio.Fase, torneio.Inscrito, torneio.Classificacao.Single().Nome));
        await PostarAsync(ana, id, "sair");
        Assert.Empty((await VerAsync(ana, id)).Classificacao);

        await PostarAsync(ana, id, "entrar");
        string cancelar = $"/api/moderacao/torneios/{id}/cancelar";
        Assert.Equal(HttpStatusCode.NotFound, (await ana.Http.PostAsJsonAsync(cancelar, new { })).StatusCode);
        (await moderador.Http.PostAsJsonAsync(cancelar, new { })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await ana.Http.GetAsync($"/api/torneios/{id}")).StatusCode);
        Assert.Contains("acabou", await ErroDe(PostarAsync(ana, id, "entrar")));
    }

    [Fact]
    public async Task AClassificacaoEFeitaUmaVezParaTodos()
    {
        int id = await TorneioAsync();
        Cliente ana = await InscritoAsync(id, "ana");
        var classificacoes = ambiente.Servidor.Services.GetRequiredService<Classificacoes>();
        RetratoDoTorneio?[] vistos = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => classificacoes.VerAsync(id)));
        Assert.All(vistos, v => Assert.Same(vistos[0], v));

        // O que é de cada um não vai para os outros, e quem entra se vê na hora.
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        Assert.Equal((true, false), ((await VerAsync(ana, id)).Inscrito, (await VerAsync(beto, id)).Inscrito));
        await PostarAsync(beto, id, "entrar");
        TorneioPublico torneio = await VerAsync(beto, id);
        Assert.Equal((true, 2), (torneio.Inscrito, torneio.Classificacao.Count));

        RetratoDoTorneio? antes = await classificacoes.VerAsync(id);
        ambiente.Relogio.Advance(TimeSpan.FromSeconds(1));
        Assert.NotSame(antes, await classificacoes.VerAsync(id));
    }

    [Fact]
    public async Task ArenaDoComecoAoFim()
    {
        int id = await TorneioAsync();
        Cliente ana = await InscritoAsync(id, "ana");
        Cliente beto = await InscritoAsync(id, "beto");
        Cliente curioso = await ambiente.RegistrarAsync(Unico("caio"));
        NoTorneio daAna = await ana.AbrirTorneioAsync(id);
        NoTorneio doBeto = await beto.AbrirTorneioAsync(id);
        await using NoTorneio doCurioso = await curioso.AbrirTorneioAsync(id);

        ambiente.Relogio.Advance(TimeSpan.FromMinutes(9));
        await Task.Delay(200);
        Assert.False(daAna.TemPartida);
        ambiente.Relogio.Advance(TimeSpan.FromSeconds(59));
        await PassarAteAsync(() => daAna.TemPartida && doBeto.TemPartida);
        string partida = daAna.Partida;
        Assert.Equal(partida, doBeto.Partida);
        Assert.False(doCurioso.TemPartida);
        Assert.Equal(partida, (await VerAsync(ana, id)).MinhaPartida);
        Assert.Contains("começou", await ErroDe((await ModeradorAsync()).Http.PostAsJsonAsync($"/api/moderacao/torneios/{id}/cancelar", new { })));

        // Ninguém joga duas ao mesmo tempo, mesmo com a página do torneio aberta.
        ambiente.Relogio.Advance(TimeSpan.FromSeconds(2));
        await Task.Delay(200);
        Assert.False(daAna.TemPartida);
        await daAna.DisposeAsync();
        await doBeto.DisposeAsync();

        EstadoPublico fim = await JogarAsync(partida, [ana, beto], "f2f3 e7e5 g2g4 d8h4");
        Assert.Equal(id, fim.Torneio);
        Assert.True(fim.Pretas!.Variacao > 0);
        TorneioPublico torneio = await VerAsync(curioso, id);
        Assert.Equal([new Classificado(fim.Pretas.Nome, 2, 1, 0, 0, null), new Classificado(fim.Brancas!.Nome, 0, 0, 0, 1, null)],
            torneio.Classificacao);
        Assert.False(torneio.Inscrito);

        // De volta à página: jogam de novo, com as cores trocadas; quem não aparece perde o ponto, mas não rating.
        daAna = await ana.AbrirTorneioAsync(id);
        doBeto = await beto.AbrirTorneioAsync(id);
        await PassarAteAsync(() => daAna.TemPartida);
        string segunda = daAna.Partida;
        int antes = doCurioso.Mudancas;
        await using (Mesa mesa = await curioso.AcompanharAsync(segunda))
        {
            Assert.Equal(fim.Pretas.Nome, (await mesa.EsperarAsync(_ => true)).Brancas!.Nome);
            await PostarAsync(beto, id, "sair");
            ambiente.Relogio.Advance(TimeSpan.FromSeconds(61));
            EstadoPublico falta = await mesa.EsperarAsync(e => e.Status == StatusDaPartida.Terminada);
            Assert.Equal((Resultado.VitoriaDasPretas, null), (falta.Resultado, falta.Pretas!.Variacao));
        }
        await PassarAteAsync(() => doCurioso.Mudancas > antes);
        torneio = await VerAsync(beto, id);
        Assert.All(torneio.Classificacao, c => Assert.Equal((2, 1, 1), (c.Pontos, c.Vitorias, c.Derrotas)));
        Assert.False(torneio.Inscrito);

        // Beto saiu e manteve os pontos. Quando volta, a partida que passa do fim não conta.
        Assert.False(daAna.TemPartida);
        await PostarAsync(beto, id, "entrar");
        ambiente.Relogio.Advance(torneio.TerminaEm - ambiente.Relogio.GetUtcNow() - TimeSpan.FromSeconds(20));
        await PassarAteAsync(() => daAna.TemPartida, 15);
        string ultima = daAna.Partida;
        ambiente.Relogio.Advance(TimeSpan.FromSeconds(25));
        await JogarAsync(ultima, [ana, beto], "f2f3 e7e5 g2g4 d8h4");
        torneio = await VerAsync(ana, id);
        Assert.Equal(FaseDoTorneio.Encerrado, torneio.Fase);
        Assert.All(torneio.Classificacao, c => Assert.Equal(2, c.Pontos));
        Assert.Contains("acabou", await ErroDe(PostarAsync(curioso, id, "entrar")));

        // Excluir a conta não muda a classificação dos outros.
        (await beto.Http.PostAsJsonAsync("/api/conta/excluir", new { senha = "senha-segura" })).EnsureSuccessStatusCode();
        ambiente.Relogio.Advance(TimeSpan.FromSeconds(1));
        torneio = await VerAsync(ana, id);
        Assert.Equal(2, torneio.Classificacao.Count);
        Assert.DoesNotContain(torneio.Classificacao, c => c.Nome == beto.Nome);
        await daAna.DisposeAsync();
        await doBeto.DisposeAsync();
    }
}
