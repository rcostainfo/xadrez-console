using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Limites;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Problemas;

public sealed record ProblemaPublico(string Id, string Fen, string[] Lances, int Valor, string[] Temas);

public sealed record RatingDeProblemas(int Valor, bool Provisorio, int Acertos, int Erros)
{
    public static RatingDeProblemas De(Treino t) => new(Rating.Arredondar(t.Valor), t.Forca.Provisoria, t.Acertos, t.Erros);
}

/// <param name="Rating">null para quem não entrou na conta.</param>
public sealed record ProximoProblema(ProblemaPublico Problema, RatingDeProblemas? Rating);

public sealed record Resposta(bool Acertou);

public sealed record RespostaRegistrada(RatingDeProblemas Rating, int Variacao);

/// <summary>
/// A solução vai junto com o problema e quem confere é o navegador. Dá para trapacear, mas só contra
/// si mesmo: este rating não entra no ranking nem na escolha de adversários.
/// </summary>
public static class ProblemasEndpoints
{
    /// <summary>Dificuldade para quem não tem conta.</summary>
    private const double ValorParaVisitante = 1100;

    /// <summary>Problemas a menos disto do rating servem igualmente, e o sorteio decide.</summary>
    private const int Faixa = 100;

    public static void MapearProblemas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/problemas");

        grupo.MapPost("/proximo", async (ClaimsPrincipal eu, Banco db, TimeProvider relogio) =>
        {
            if (eu.FindFirstValue(ClaimTypes.NameIdentifier) is not { } id)
            {
                return new ProximoProblema(Publicar(await SortearAsync(db, ValorParaVisitante, null)), null);
            }

            await using var transacao = await db.Database.BeginTransactionAsync();
            Treino treino = await TravarAsync(db, id, relogio.GetUtcNow());
            Problema problema = treino.ProblemaId is { } atual
                ? await db.Problemas.SingleAsync(p => p.Id == atual)
                : await SortearAsync(db, treino.Valor, id);
            treino.ProblemaId = problema.Id;
            await db.SaveChangesAsync();
            await transacao.CommitAsync();
            return new ProximoProblema(Publicar(problema), RatingDeProblemas.De(treino));
        }).RequireRateLimiting(LimitesDeUso.Sorteio);

        grupo.MapPost("/{id}/resposta", async (string id, Resposta resposta, ClaimsPrincipal eu, Banco db,
            TimeProvider relogio) =>
        {
            string usuarioId = eu.FindFirstValue(ClaimTypes.NameIdentifier)!;
            DateTimeOffset agora = relogio.GetUtcNow();
            await using var transacao = await db.Database.BeginTransactionAsync();
            Treino treino = await TravarAsync(db, usuarioId, agora);
            if (treino.ProblemaId != id)
            {
                return Results.Problem(title: "Este problema já foi respondido.", statusCode: StatusCodes.Status400BadRequest);
            }

            int variacao = treino.Responder(await db.Problemas.SingleAsync(p => p.Id == id), resposta.Acertou, agora);
            if (await db.ProblemasFeitos.FindAsync(usuarioId, id) is { } feito)
            {
                (feito.Acertou, feito.FeitoEm) = (resposta.Acertou, agora);
            }
            else
            {
                db.ProblemasFeitos.Add(new ProblemaFeito
                {
                    UsuarioId = usuarioId,
                    ProblemaId = id,
                    Acertou = resposta.Acertou,
                    FeitoEm = agora
                });
            }
            await db.SaveChangesAsync();
            await transacao.CommitAsync();
            return Results.Ok(new RespostaRegistrada(RatingDeProblemas.De(treino), variacao));
        }).RequireAuthorization();
    }

    /// <summary>Um problema perto da dificuldade pedida; os que o usuário já fez só voltam quando acabam os outros.</summary>
    private static Task<Problema> SortearAsync(Banco db, double valor, string? usuarioId) => db.Problemas
        .OrderBy(p => db.ProblemasFeitos.Any(f => f.UsuarioId == usuarioId && f.ProblemaId == p.Id))
        .ThenBy(p => (int)(Math.Abs(p.Valor - valor) / Faixa))
        .ThenBy(_ => EF.Functions.Random())
        .FirstAsync();

    /// <summary>Lê o treino do usuário, criando se preciso, e segura a linha até o fim da transação.</summary>
    private static async Task<Treino> TravarAsync(Banco db, string usuarioId, DateTimeOffset agora)
    {
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Treinos" ("UsuarioId", "Valor", "Desvio", "Volatilidade", "Acertos", "Erros", "AtualizadoEm")
            VALUES ({usuarioId}, {Treino.Inicial.Valor}, {Treino.Inicial.Desvio}, {Treino.Inicial.Volatilidade}, 0, 0, {agora})
            ON CONFLICT DO NOTHING
            """);
        return await db.Treinos.FromSql($"""SELECT * FROM "Treinos" WHERE "UsuarioId" = {usuarioId} FOR UPDATE""").SingleAsync();
    }

    private static ProblemaPublico Publicar(Problema p) => new(p.Id, p.Fen, p.Lances.Split(' '), p.Valor, p.Temas.Split(' '));
}
