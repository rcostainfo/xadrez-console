using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Fila;
using Xadrez.Servidor.Moderacao;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Torneios;

public sealed record NovoTorneio(string? Nome, int Minutos, int Incremento, DateTimeOffset ComecaEm, int Duracao);

public sealed record TorneioCriado(int Id);

public sealed record ResumoDoTorneio(int Id, string Nome, int Minutos, int Incremento, DateTimeOffset ComecaEm,
    DateTimeOffset TerminaEm, FaseDoTorneio Fase, int Inscritos);

/// <param name="Partida">Partida em andamento, para assistir.</param>
public sealed record Classificado(string Nome, int Pontos, int Vitorias, int Empates, int Derrotas, string? Partida);

/// <param name="FaltamMs">Até começar ou, se já começou, até acabar. O relógio de quem vê pode estar errado.</param>
/// <param name="Inscrito">Se eu recebo partidas; false também para quem saiu no meio.</param>
/// <param name="MinhaPartida">A que estou jogando neste torneio.</param>
public sealed record TorneioPublico(int Id, string Nome, int Minutos, int Incremento, DateTimeOffset ComecaEm,
    DateTimeOffset TerminaEm, FaseDoTorneio Fase, long FaltamMs, bool Inscrito, string? MinhaPartida,
    IReadOnlyList<Classificado> Classificacao);

public static class TorneiosEndpoints
{
    private const int EncerradosNaLista = 10;
    private static readonly TimeSpan MaiorAntecedencia = TimeSpan.FromDays(60);

    public static void MapearTorneios(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/torneios").ComRecusas();

        // Os que ainda não acabaram, do mais próximo ao mais distante, e depois os últimos encerrados.
        grupo.MapGet("/", async (Banco db, TimeProvider relogio) =>
        {
            DateTimeOffset agora = relogio.GetUtcNow();
            var abertos = await ResumirAsync(db, db.Torneios.Where(t => t.TerminaEm > agora).OrderBy(t => t.ComecaEm), agora);
            var encerrados = await ResumirAsync(db, db.Torneios.Where(t => t.TerminaEm <= agora)
                .OrderByDescending(t => t.TerminaEm).Take(EncerradosNaLista), agora);
            return abertos.Concat(encerrados);
        });

        grupo.MapGet("/{id:int}", async (int id, ClaimsPrincipal eu, Classificacoes classificacoes, TimeProvider relogio) =>
            await classificacoes.VerAsync(id) is { } retrato
                ? Results.Ok(Descrever(retrato, eu.FindFirstValue(ClaimTypes.NameIdentifier), relogio.GetUtcNow()))
                : Results.NotFound());

        grupo.MapPost("/{id:int}/entrar", async (int id, ClaimsPrincipal eu, Banco db, Arena arena, Classificacoes classificacoes, TimeProvider relogio) =>
        {
            string meuId = AmigosEndpoints.MeuId(eu);
            (await db.Users.AsNoTracking().SingleAsync(u => u.Id == meuId)).ExigirLiberado();
            await ExigirAbertoAsync(db, id, relogio);
            DateTimeOffset agora = relogio.GetUtcNow();
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "Inscricoes" ("TorneioId", "UsuarioId", "CriadaEm", "Pausada") VALUES ({id}, {meuId}, {agora}, FALSE)
                ON CONFLICT ("TorneioId", "UsuarioId") DO UPDATE SET "Pausada" = FALSE
                """);
            // Quem acabou de entrar ou sair vê isso logo, sem esperar o próximo aviso.
            classificacoes.Esquecer(id);
            arena.Mudou(id);
            return Results.NoContent();
        }).RequireAuthorization();

        grupo.MapPost("/{id:int}/sair", async (int id, ClaimsPrincipal eu, Banco db, Arena arena, Classificacoes classificacoes, TimeProvider relogio) =>
        {
            string meuId = AmigosEndpoints.MeuId(eu);
            await ExigirAbertoAsync(db, id, relogio);
            var minha = db.Inscricoes.Where(i => i.TorneioId == id && i.UsuarioId == meuId);
            if (await db.Partidas.AnyAsync(p => p.TorneioId == id && (p.BrancasId == meuId || p.PretasId == meuId)))
            {
                await minha.ExecuteUpdateAsync(s => s.SetProperty(i => i.Pausada, true));
            }
            else
            {
                await minha.ExecuteDeleteAsync();
            }
            // Quem acabou de entrar ou sair vê isso logo, sem esperar o próximo aviso.
            classificacoes.Esquecer(id);
            arena.Mudou(id);
            return Results.NoContent();
        }).RequireAuthorization();

        var moderacao = app.MapGroup("/api/moderacao/torneios").RequireAuthorization().SoModeracao().ComRecusas();

        moderacao.MapPost("/", async (NovoTorneio novo, Banco db, TimeProvider relogio) =>
        {
            string nome = novo.Nome?.Trim() ?? "";
            if (nome.Length is < 3 or > Torneio.TamanhoDoNome || nome.Any(char.IsControl))
            {
                throw new XadrezException($"Dê um nome de 3 a {Torneio.TamanhoDoNome} caracteres.");
            }
            if (!Ritmo.Ranqueados.Contains(new Ritmo(novo.Minutos, novo.Incremento)))
            {
                throw new XadrezException("Esse ritmo não está disponível em torneios.");
            }
            if (novo.Duracao is < 20 or > 240)
            {
                throw new XadrezException("O torneio precisa durar de 20 minutos a 4 horas.");
            }
            DateTimeOffset agora = relogio.GetUtcNow();
            if (novo.ComecaEm <= agora || novo.ComecaEm > agora + MaiorAntecedencia)
            {
                throw new XadrezException("Escolha um começo no futuro, em até 60 dias.");
            }
            DateTimeOffset comeca = novo.ComecaEm.ToUniversalTime();
            var torneio = new Torneio
            {
                Nome = nome,
                Minutos = novo.Minutos,
                Incremento = novo.Incremento,
                ComecaEm = comeca,
                TerminaEm = comeca.AddMinutes(novo.Duracao)
            };
            db.Torneios.Add(torneio);
            await db.SaveChangesAsync();
            return new TorneioCriado(torneio.Id);
        });

        moderacao.MapPost("/{id:int}/cancelar", async (int id, Banco db, Classificacoes classificacoes, TimeProvider relogio) =>
        {
            DateTimeOffset agora = relogio.GetUtcNow();
            if (await db.Torneios.Where(t => t.Id == id && t.ComecaEm > agora).ExecuteDeleteAsync() == 0)
            {
                throw new XadrezException("Só dá para cancelar um torneio que ainda não começou.");
            }
            classificacoes.Esquecer(id);
            return Results.NoContent();
        });
    }

    private static async Task ExigirAbertoAsync(Banco db, int id, TimeProvider relogio)
    {
        DateTimeOffset agora = relogio.GetUtcNow();
        if (!await db.Torneios.AnyAsync(t => t.Id == id && t.TerminaEm > agora))
        {
            throw new XadrezException("Este torneio já acabou ou foi cancelado.");
        }
    }

    private static async Task<List<ResumoDoTorneio>> ResumirAsync(Banco db, IQueryable<Torneio> torneios, DateTimeOffset agora) =>
        [.. (await torneios.Select(t => new { T = t, Inscritos = db.Inscricoes.Count(i => i.TorneioId == t.Id) }).ToListAsync())
            .Select(x => new ResumoDoTorneio(x.T.Id, x.T.Nome, x.T.Minutos, x.T.Incremento, x.T.ComecaEm, x.T.TerminaEm,
                x.T.FaseEm(agora), x.Inscritos))];

    private static TorneioPublico Descrever(RetratoDoTorneio retrato, string? meuId, DateTimeOffset agora)
    {
        Torneio torneio = retrato.Torneio;
        FaseDoTorneio fase = torneio.FaseEm(agora);
        DateTimeOffset marco = fase == FaseDoTorneio.Agendado ? torneio.ComecaEm : torneio.TerminaEm;
        return new TorneioPublico(torneio.Id, torneio.Nome, torneio.Minutos, torneio.Incremento, torneio.ComecaEm,
            torneio.TerminaEm, fase, Math.Max(0, (long)(marco - agora).TotalMilliseconds),
            meuId != null && retrato.Inscritos.Contains(meuId),
            meuId == null ? null : retrato.PartidaDe.GetValueOrDefault(meuId), retrato.Classificacao);
    }
}
