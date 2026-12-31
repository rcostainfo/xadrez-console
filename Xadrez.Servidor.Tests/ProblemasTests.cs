using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Problemas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Tests;

public sealed class ProblemasTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private static async Task<ProximoProblema> ProximoAsync(Cliente cliente)
    {
        var resposta = await cliente.Http.PostAsJsonAsync("/api/problemas/proximo", new { });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<ProximoProblema>(Cliente.Json))!;
    }

    private static Task<HttpResponseMessage> ResponderAsync(Cliente cliente, string id, bool acertou) =>
        cliente.Http.PostAsJsonAsync($"/api/problemas/{id}/resposta", new { acertou });

    [Fact]
    public void TodosOsProblemasSaoValidos()
    {
        int total = 0;
        foreach (Problema p in Acervo.Ler())
        {
            total++;
            Situacao situacao = Fen.Ler(p.Fen);
            string[] lances = p.Lances.Split(' ');
            foreach (string texto in lances)
            {
                Lance lance = Lance.Ler(texto);
                Assert.True(situacao.LancesLegais.Contains(lance), $"{p.Id}: {texto}");
                situacao = situacao.Aplicar(lance);
            }
            // O adversário começa e o jogador termina.
            Assert.True(lances.Length >= 2 && lances.Length % 2 == 0, p.Id);
            Assert.True(!p.Temas.Contains("mateIn") || situacao.Xequemate, p.Id);
        }
        Assert.InRange(total, 5000, 20000);
    }

    [Fact]
    public async Task RespostaMexeNoRatingUmaVezSo()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        ProximoProblema primeiro = await ProximoAsync(ana);
        Assert.Equal(new RatingDeProblemas(1200, true, 0, 0), primeiro.Rating);
        Assert.InRange(primeiro.Problema.Valor, 1100, 1300);
        // Pedir de novo não troca o problema.
        Assert.Equal(primeiro.Problema.Id, (await ProximoAsync(ana)).Problema.Id);

        HttpResponseMessage[] respostas = await Task.WhenAll(
            Enumerable.Range(0, 4).Select(_ => ResponderAsync(ana, primeiro.Problema.Id, true)));
        HttpResponseMessage aceita = Assert.Single(respostas, r => r.IsSuccessStatusCode);
        var registrada = (await aceita.Content.ReadFromJsonAsync<RespostaRegistrada>(Cliente.Json))!;
        Assert.True(registrada.Variacao > 0);
        Assert.Equal((1200 + registrada.Variacao, 1, 0),
            (registrada.Rating.Valor, registrada.Rating.Acertos, registrada.Rating.Erros));

        ProximoProblema segundo = await ProximoAsync(ana);
        Assert.NotEqual(primeiro.Problema.Id, segundo.Problema.Id);
        var errada = (await (await ResponderAsync(ana, segundo.Problema.Id, false))
            .Content.ReadFromJsonAsync<RespostaRegistrada>(Cliente.Json))!;
        Assert.True(errada.Variacao < 0);

        var perfil = await ana.Http.GetFromJsonAsync<Perfil>($"/api/jogadores/{ana.Nome}", Cliente.Json);
        Assert.Equal(errada.Rating, perfil!.Problemas);
    }

    [Fact]
    public async Task NaoRepeteEnquantoHouverOutros()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        var fabrica = ambiente.Servidor.Services.GetRequiredService<IDbContextFactory<Banco>>();
        await using Banco db = await fabrica.CreateDbContextAsync();
        string eu = (await db.Users.SingleAsync(u => u.UserName == ana.Nome)).Id;
        string ultimo = (await db.Problemas.OrderByDescending(p => p.Valor).FirstAsync()).Id;
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "ProblemasFeitos" SELECT {eu}, "Id", true, now() FROM "Problemas" WHERE "Id" <> {ultimo}
            """);

        Assert.Equal(ultimo, (await ProximoAsync(ana)).Problema.Id);
        // Feitos todos, volta a oferecer os do nível, e responder a um repetido funciona.
        Assert.True((await ResponderAsync(ana, ultimo, true)).IsSuccessStatusCode);
        ProximoProblema repetido = await ProximoAsync(ana);
        Assert.True((await ResponderAsync(ana, repetido.Problema.Id, false)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task VisitanteTreinaSemRating()
    {
        var visitante = new Cliente(ambiente, "x");
        ProximoProblema proximo = await ProximoAsync(visitante);
        Assert.Null(proximo.Rating);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ResponderAsync(visitante, proximo.Problema.Id, true)).StatusCode);
    }

    [Fact]
    public async Task CopiaEExclusaoIncluemOsProblemas()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        string id = (await ProximoAsync(ana)).Problema.Id;
        await ResponderAsync(ana, id, true);
        await ProximoAsync(ana);
        Assert.Contains($"\"problemaId\":\"{id}\"", await ana.Http.GetStringAsync("/api/conta/dados"));

        var fabrica = ambiente.Servidor.Services.GetRequiredService<IDbContextFactory<Banco>>();
        await using Banco db = await fabrica.CreateDbContextAsync();
        string eu = (await db.Users.SingleAsync(u => u.UserName == ana.Nome)).Id;
        (await ana.Http.PostAsJsonAsync("/api/conta/excluir", new { senha = "senha-segura" })).EnsureSuccessStatusCode();
        Assert.False(await db.Treinos.AnyAsync(t => t.UsuarioId == eu));
        Assert.False(await db.ProblemasFeitos.AnyAsync(f => f.UsuarioId == eu));
    }
}
