using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Problemas;

namespace Xadrez.Servidor.Ranking;

public sealed record LinhaDoRanking(string Nome, int Valor, int Vitorias, int Empates, int Derrotas);

public sealed record RatingPublico(Categoria Categoria, int Valor, bool Provisorio, int Vitorias, int Empates, int Derrotas);

/// <param name="Cor">Cor com que o dono do perfil jogou.</param>
public sealed record PartidaDoPerfil(string Id, string Adversario, Cor Cor, Categoria Categoria, bool Ranqueada,
    Resultado Resultado, int? Variacao, DateTimeOffset TerminadaEm);

/// <param name="Problemas">null para quem nunca respondeu a um.</param>
public sealed record Perfil(string Nome, DateTimeOffset CriadoEm, IReadOnlyList<RatingPublico> Ratings,
    RatingDeProblemas? Problemas, IReadOnlyList<PartidaDoPerfil> Partidas);

public static class RankingEndpoints
{
    /// <summary>Quem para de jogar por este tempo sai da tabela até voltar.</summary>
    private static readonly TimeSpan Inatividade = TimeSpan.FromDays(60);

    public static void MapearRanking(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/ranking/{categoria}", async (string categoria, Banco db, TimeProvider relogio) =>
        {
            if (!Enum.TryParse(categoria, ignoreCase: true, out Categoria escolhida) || !Enum.IsDefined(escolhida))
            {
                return Results.NotFound();
            }
            DateTimeOffset limite = relogio.GetUtcNow() - Inatividade;
            var lideres = await db.Ratings.AsNoTracking()
                .Where(r => r.Categoria == escolhida && r.Desvio <= Forca.DesvioProvisorio && r.AtualizadoEm > limite
                    && r.Usuario.SuspensoEm == null)
                .OrderByDescending(r => r.Valor).ThenBy(r => r.UsuarioId)
                .Take(100)
                .Select(r => new { r.Usuario.UserName, r.Valor, r.Vitorias, r.Empates, r.Derrotas })
                .ToListAsync();
            return Results.Ok(lideres.Select(r =>
                new LinhaDoRanking(r.UserName!, Rating.Arredondar(r.Valor), r.Vitorias, r.Empates, r.Derrotas)));
        });

        app.MapGet("/api/jogadores/{nome}", async (string nome, Banco db) =>
        {
            string normalizado = nome.ToUpperInvariant();
            var usuario = await db.Users.AsNoTracking()
                .Where(u => u.NormalizedUserName == normalizado && u.ExcluidoEm == null)
                .Select(u => new { u.Id, u.UserName, u.CriadoEm })
                .SingleOrDefaultAsync();
            if (usuario == null)
            {
                return Results.NotFound();
            }

            List<Rating> ratings = await db.Ratings.AsNoTracking()
                .Where(r => r.UsuarioId == usuario.Id).ToListAsync();
            Treino? treino = await db.Treinos.AsNoTracking()
                .SingleOrDefaultAsync(t => t.UsuarioId == usuario.Id && t.Acertos + t.Erros > 0);
            List<PartidaOnline> partidas = await db.Partidas.AsNoTracking()
                .Include(p => p.Brancas).Include(p => p.Pretas)
                .Where(p => p.Status == StatusDaPartida.Terminada
                    && (p.BrancasId == usuario.Id || p.PretasId == usuario.Id))
                .OrderByDescending(p => p.TerminadaEm)
                .Take(20)
                .ToListAsync();

            return Results.Ok(new Perfil(
                usuario.UserName!,
                usuario.CriadoEm,
                [.. ratings.OrderBy(r => r.Categoria).Select(r => new RatingPublico(r.Categoria,
                    Rating.Arredondar(r.Valor), r.Forca.Provisoria, r.Vitorias, r.Empates, r.Derrotas))],
                treino == null ? null : RatingDeProblemas.De(treino),
                [.. partidas.Select(p =>
                {
                    Cor cor = p.CorDe(usuario.Id)!.Value;
                    return new PartidaDoPerfil(p.Id, (cor == Cor.Branca ? p.Pretas : p.Brancas)!.UserName!, cor,
                        p.Categoria, p.Ranqueada, p.Resultado,
                        cor == Cor.Branca ? p.VariacaoBrancas : p.VariacaoPretas, p.TerminadaEm!.Value);
                })]));
        });
    }
}
