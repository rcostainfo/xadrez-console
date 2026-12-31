using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xadrez.Core;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Limites;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Amigos;

public sealed record Pessoa(string? Nome);

/// <param name="Cor">Cor de quem desafia; null sorteia.</param>
public sealed record NovoDesafio(string? Nome, int Minutos, int Incremento, Cor? Cor);

/// <param name="Partida">Partida em andamento, para assistir.</param>
/// <param name="NaoLidas">Mensagens dele que eu ainda não vi.</param>
public sealed record Amigo(string Nome, bool Online, string? Partida, int NaoLidas);

public sealed record DesafioRecebido(string Partida, string De, int InicialMs, int IncrementoMs);

/// <summary>Tudo o que o jogador vê sobre amigos, de uma vez.</summary>
public sealed record ListaDeAmigos(IReadOnlyList<Amigo> Amigos, IReadOnlyList<string> Recebidos,
    IReadOnlyList<string> Enviados, IReadOnlyList<string> Bloqueados, IReadOnlyList<DesafioRecebido> Desafios);

public static class AmigosEndpoints
{
    private const int MaximoDeAmigos = 200;
    private const int MaximoDePedidos = 20;

    public static void MapearAmigos(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/amigos").RequireAuthorization().ComRecusas();
        var acoes = grupo.MapGroup("").RequireRateLimiting(LimitesDeUso.Acoes);

        grupo.MapGet("/", ListarAsync);
        acoes.MapPost("/pedir", PedirAsync);
        acoes.MapPost("/aceitar", AceitarAsync);
        acoes.MapPost("/desafiar", DesafiarAsync);

        // Também recusa um pedido recebido e desiste de um enviado.
        acoes.MapPost("/remover", async (Pessoa pessoa, ClaimsPrincipal eu, Banco db, GerenciadorDePartidas partidas, Avisos avisos) =>
        {
            Usuario outro = await BuscarAsync(db, pessoa.Nome);
            await SepararAsync(db, partidas, MeuId(eu), outro.Id);
            avisos.Avisar(MeuId(eu), outro.Id);
            return Results.NoContent();
        });

        acoes.MapPost("/bloquear", async (Pessoa pessoa, ClaimsPrincipal eu, Banco db, GerenciadorDePartidas partidas, Avisos avisos) =>
        {
            string meuId = MeuId(eu);
            Usuario outro = await BuscarAsync(db, pessoa.Nome);
            if (outro.Id == meuId)
            {
                throw new XadrezException("Você não pode bloquear a si mesmo.");
            }
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "Bloqueios" ("AutorId", "BloqueadoId") VALUES ({meuId}, {outro.Id}) ON CONFLICT DO NOTHING
                """);
            await SepararAsync(db, partidas, meuId, outro.Id);
            avisos.Avisar(meuId, outro.Id);
            return Results.NoContent();
        });

        acoes.MapPost("/desbloquear", async (Pessoa pessoa, ClaimsPrincipal eu, Banco db, Avisos avisos) =>
        {
            string meuId = MeuId(eu);
            Usuario outro = await BuscarAsync(db, pessoa.Nome);
            await db.Bloqueios.Where(b => b.AutorId == meuId && b.BloqueadoId == outro.Id).ExecuteDeleteAsync();
            avisos.Avisar(meuId);
            return Results.NoContent();
        });
    }

    /// <summary>Responde às regras violadas com a mensagem delas, pronta para mostrar.</summary>
    internal static RouteGroupBuilder ComRecusas(this RouteGroupBuilder grupo) =>
        grupo.AddEndpointFilter(async (contexto, proximo) =>
        {
            try
            {
                return await proximo(contexto);
            }
            catch (XadrezException e)
            {
                return Results.Problem(title: e.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        });

    private static async Task<ListaDeAmigos> ListarAsync(ClaimsPrincipal eu, Banco db, Avisos avisos, TimeProvider relogio)
    {
        string meuId = MeuId(eu);
        var amizades = await db.Amizades.AsNoTracking()
            .Where(a => a.MenorId == meuId || a.MaiorId == meuId)
            .Select(a => new
            {
                Id = a.MenorId == meuId ? a.MaiorId : a.MenorId,
                Nome = (a.MenorId == meuId ? a.Maior : a.Menor).UserName!,
                Aceita = a.AceitaEm != null,
                Minha = a.AutorId == meuId
            })
            .ToListAsync();

        List<string> ids = [.. amizades.Where(a => a.Aceita).Select(a => a.Id)];
        var jogando = await db.Partidas.AsNoTracking()
            .Where(p => p.Status == StatusDaPartida.EmAndamento && (ids.Contains(p.BrancasId!) || ids.Contains(p.PretasId!)))
            .Select(p => new { p.Id, p.BrancasId, p.PretasId })
            .ToListAsync();
        Dictionary<string, int> naoLidas = await db.Mensagens
            .Where(m => m.ParaId == meuId && !m.Lida)
            .GroupBy(m => m.AutorId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        DateTimeOffset limite = relogio.GetUtcNow() - PartidaOnline.ValidadeDoConvite;

        return new ListaDeAmigos(
            [.. amizades.Where(a => a.Aceita)
                .Select(a => new Amigo(a.Nome, avisos.Online(a.Id),
                    jogando.Find(p => p.BrancasId == a.Id || p.PretasId == a.Id)?.Id,
                    naoLidas.GetValueOrDefault(a.Id)))
                .OrderByDescending(a => a.Online).ThenBy(a => a.Nome, StringComparer.OrdinalIgnoreCase)],
            [.. amizades.Where(a => !a.Aceita && !a.Minha).Select(a => a.Nome).Order(StringComparer.OrdinalIgnoreCase)],
            [.. amizades.Where(a => !a.Aceita && a.Minha).Select(a => a.Nome).Order(StringComparer.OrdinalIgnoreCase)],
            await db.Bloqueios.Where(b => b.AutorId == meuId).Select(b => b.Bloqueado.UserName!).Order().ToListAsync(),
            await db.Partidas
                .Where(p => p.ConvidadoId == meuId && p.Status == StatusDaPartida.Aguardando && p.CriadaEm > limite)
                .OrderBy(p => p.CriadaEm)
                .Select(p => new DesafioRecebido(p.Id, (p.BrancasId == p.CriadorId ? p.Brancas : p.Pretas)!.UserName!,
                    p.InicialMs, p.IncrementoMs))
                .ToListAsync());
    }

    private static async Task<IResult> PedirAsync(Pessoa pessoa, ClaimsPrincipal eu, Banco db, Avisos avisos, TimeProvider relogio)
    {
        string meuId = MeuId(eu);
        (await db.Users.AsNoTracking().SingleAsync(u => u.Id == meuId)).ExigirLiberado();
        Usuario outro = await BuscarAsync(db, pessoa.Nome);
        if (outro.Id == meuId)
        {
            throw new XadrezException("Você não pode adicionar a si mesmo.");
        }
        List<Bloqueio> bloqueios = await db.Bloqueios.AsNoTracking().Where(b => (b.AutorId == meuId && b.BloqueadoId == outro.Id)
            || (b.AutorId == outro.Id && b.BloqueadoId == meuId)).ToListAsync();
        if (bloqueios.Count > 0)
        {
            throw new XadrezException(bloqueios.Exists(b => b.AutorId == meuId)
                ? $"Você bloqueou {outro.UserName}. Desbloqueie antes de adicionar."
                : "Esse jogador não está recebendo pedidos.");
        }

        if (await AmizadeAsync(db, meuId, outro.Id) is { } existente)
        {
            // Os dois pediram: é o mesmo que aceitar.
            return existente.AceitaEm == null && existente.AutorId != meuId
                ? await AceitarAsync(pessoa, eu, db, avisos, relogio)
                : Results.NoContent();
        }
        if (await db.Amizades.CountAsync(a => a.AutorId == meuId && a.AceitaEm == null) >= MaximoDePedidos)
        {
            throw new XadrezException($"Você já tem {MaximoDePedidos} pedidos sem resposta. Cancele algum antes.");
        }
        await ExigirVagaAsync(db, meuId, "Você");
        db.Amizades.Add(Amizade.Pedir(meuId, outro.Id, relogio.GetUtcNow()));
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Os dois pediram no mesmo instante; o pedido do outro já aparece para aceitar.
        }
        avisos.Avisar(meuId, outro.Id);
        return Results.NoContent();
    }

    private static async Task<IResult> AceitarAsync(Pessoa pessoa, ClaimsPrincipal eu, Banco db, Avisos avisos, TimeProvider relogio)
    {
        string meuId = MeuId(eu);
        Usuario outro = await BuscarAsync(db, pessoa.Nome);
        if (await AmizadeAsync(db, meuId, outro.Id) is not { } amizade || (amizade.AceitaEm == null && amizade.AutorId == meuId))
        {
            throw new XadrezException("Esse pedido não existe mais.");
        }
        if (amizade.AceitaEm == null)
        {
            await ExigirVagaAsync(db, meuId, "Você");
            await ExigirVagaAsync(db, outro.Id, outro.UserName!);
            var (menor, maior) = Amizade.Par(meuId, outro.Id);
            // Não ressuscita um pedido cancelado neste meio tempo.
            await db.Amizades.Where(a => a.MenorId == menor && a.MaiorId == maior)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.AceitaEm, relogio.GetUtcNow()));
        }
        avisos.Avisar(meuId, outro.Id);
        return Results.NoContent();
    }

    private static async Task<IResult> DesafiarAsync(NovoDesafio desafio, ClaimsPrincipal eu, Banco db, GerenciadorDePartidas partidas)
    {
        string meuId = MeuId(eu);
        Usuario outro = await BuscarAsync(db, desafio.Nome);
        if (await AmizadeAsync(db, meuId, outro.Id) is not { AceitaEm: not null })
        {
            throw new XadrezException("Só dá para desafiar quem é seu amigo.");
        }
        string id = await partidas.CriarAsync(meuId, new NovaPartida(desafio.Minutos, desafio.Incremento, desafio.Cor), outro.Id);
        return Results.Ok(new PartidaCriada(id));
    }

    /// <summary>Desfaz a amizade ou o pedido e cancela os desafios entre os dois.</summary>
    private static async Task SepararAsync(Banco db, GerenciadorDePartidas partidas, string a, string b)
    {
        var (menor, maior) = Amizade.Par(a, b);
        await db.Amizades.Where(x => x.MenorId == menor && x.MaiorId == maior).ExecuteDeleteAsync();
        var desafios = await db.Partidas.AsNoTracking()
            .Where(p => p.Status == StatusDaPartida.Aguardando
                && ((p.CriadorId == a && p.ConvidadoId == b) || (p.CriadorId == b && p.ConvidadoId == a)))
            .Select(p => p.Id)
            .ToListAsync();
        foreach (string id in desafios)
        {
            try
            {
                await partidas.AlterarAsync(id, (p, agora) => p.CancelarConvite(a, agora));
            }
            catch (XadrezException)
            {
                // Foi aceito ou cancelado neste meio tempo.
            }
        }
    }

    private static async Task ExigirVagaAsync(Banco db, string usuarioId, string quem)
    {
        if (await db.Amizades.CountAsync(a => a.AceitaEm != null && (a.MenorId == usuarioId || a.MaiorId == usuarioId)) >= MaximoDeAmigos)
        {
            throw new XadrezException($"{quem} já tem {MaximoDeAmigos} amigos, o máximo.");
        }
    }

    internal static Task<Amizade?> AmizadeAsync(Banco db, string a, string b)
    {
        var (menor, maior) = Amizade.Par(a, b);
        return db.Amizades.AsNoTracking().SingleOrDefaultAsync(x => x.MenorId == menor && x.MaiorId == maior);
    }

    internal static async Task<Usuario> BuscarAsync(Banco db, string? nome)
    {
        string normalizado = (nome ?? "").Trim().ToUpperInvariant();
        return await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.NormalizedUserName == normalizado && u.ExcluidoEm == null)
            ?? throw new XadrezException("Não existe jogador com esse nome.");
    }

    internal static string MeuId(ClaimsPrincipal eu) => eu.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
