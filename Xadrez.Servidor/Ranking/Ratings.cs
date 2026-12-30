using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Ranking;

public static class Ratings
{
    public static async Task<Forca> ForcaDeAsync(this Banco db, string usuarioId, Categoria categoria) =>
        (await db.Ratings.AsNoTracking()
            .SingleOrDefaultAsync(r => r.UsuarioId == usuarioId && r.Categoria == categoria))?.Forca ?? Forca.Inicial;

    /// <summary>
    /// Atualiza os ratings pelo resultado da partida. Precisa rodar na mesma transação que grava o fim
    /// dela, para o resultado nunca valer sem o rating, nem o rating duas vezes.
    /// </summary>
    public static async Task AplicarAsync(Banco db, PartidaOnline partida, DateTimeOffset agora)
    {
        Categoria categoria = partida.Categoria;
        string[] ids = [partida.BrancasId!, partida.PretasId!];
        Array.Sort(ids, StringComparer.Ordinal);

        // Sempre na mesma ordem: um jogador pode terminar duas partidas ao mesmo tempo, e travar as
        // linhas em ordens diferentes levaria a um impasse no banco.
        var linhas = new Dictionary<string, Rating>();
        foreach (string id in ids)
        {
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "Ratings" ("UsuarioId", "Categoria", "Valor", "Desvio", "Volatilidade",
                    "Vitorias", "Empates", "Derrotas", "AtualizadoEm")
                VALUES ({id}, {categoria.ToString()}, {Forca.Inicial.Valor}, {Forca.Inicial.Desvio},
                    {Forca.Inicial.Volatilidade}, 0, 0, 0, {agora})
                ON CONFLICT DO NOTHING
                """);
            linhas[id] = await db.Ratings.FromSql($"""
                SELECT * FROM "Ratings"
                WHERE "UsuarioId" = {id} AND "Categoria" = {categoria.ToString()}
                FOR UPDATE
                """).SingleAsync();
        }

        Rating brancas = linhas[partida.BrancasId!];
        Rating pretas = linhas[partida.PretasId!];
        var antes = (Rating.Arredondar(brancas.Valor), Rating.Arredondar(pretas.Valor));
        partida.RegistrarRating(antes, Rating.Aplicar(brancas, pretas, partida.Resultado, agora));
    }
}
