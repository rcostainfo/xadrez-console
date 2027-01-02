using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Limites;

namespace Xadrez.Servidor.Partidas;

/// <param name="Cor">Cor de quem cria; null sorteia.</param>
public sealed record NovaPartida(int Minutos, int Incremento, Cor? Cor);

public sealed record PartidaCriada(string Id);

public sealed record ResumoDaPartida(string Id, StatusDaPartida Status, Cor MinhaCor, string? Adversario,
    int InicialMs, int IncrementoMs, Resultado Resultado, DateTimeOffset CriadaEm);

public static class PartidasEndpoints
{
    public static void MapearPartidas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/partidas").RequireAuthorization();

        grupo.MapPost("/", async (NovaPartida nova, ClaimsPrincipal eu, GerenciadorDePartidas partidas) =>
        {
            try
            {
                return Results.Ok(new PartidaCriada(await partidas.CriarAsync(MeuId(eu), nova)));
            }
            catch (XadrezException e)
            {
                return Erro(e.Message);
            }
        }).RequireRateLimiting(LimitesDeUso.Acoes);

        // As 20 mais recentes, sem as canceladas nem os convites vencidos.
        grupo.MapGet("/", async (ClaimsPrincipal eu, Banco db, TimeProvider relogio) =>
        {
            string id = MeuId(eu);
            DateTimeOffset limite = relogio.GetUtcNow() - PartidaOnline.ValidadeDoConvite;
            return await db.Partidas
                .Where(p => (p.BrancasId == id || p.PretasId == id)
                    && p.Status != StatusDaPartida.Cancelada
                    && (p.Status != StatusDaPartida.Aguardando || p.CriadaEm > limite))
                .OrderByDescending(p => p.CriadaEm)
                .Take(20)
                .Select(p => new ResumoDaPartida(p.Id, p.Status,
                    p.BrancasId == id ? Cor.Branca : Cor.Preta,
                    (p.BrancasId == id ? p.Pretas!.UserName : p.Brancas!.UserName) ?? p.Convidado!.UserName,
                    p.InicialMs, p.IncrementoMs, p.Resultado, p.CriadaEm))
                .ToListAsync();
        });

        // Só as terminadas: a análise de uma partida em andamento seria ajuda para jogar.
        app.MapGet("/api/partidas/{id}", async (string id, Banco db, TimeProvider relogio) =>
            await db.Partidas.AsNoTracking().Include(p => p.Brancas).Include(p => p.Pretas)
                .SingleOrDefaultAsync(p => p.Id == id && p.Status == StatusDaPartida.Terminada) is { } partida
                ? Results.Ok(EstadoPublico.De(partida, _ => false, relogio.GetUtcNow()))
                : Results.NotFound());
    }

    private static string MeuId(ClaimsPrincipal eu) => eu.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private static IResult Erro(string mensagem) =>
        Results.Problem(title: mensagem, statusCode: StatusCodes.Status400BadRequest);
}
