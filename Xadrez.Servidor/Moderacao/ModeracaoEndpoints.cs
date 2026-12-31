using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Moderacao;

/// <param name="Partida">Partida em que aconteceu.</param>
/// <param name="Conversa">Ou o nome de quem mandou as mensagens.</param>
public sealed record NovaDenuncia(string? Partida, string? Conversa, MotivoDaDenuncia Motivo, string? Detalhe);
public sealed record Decisao(string? Nome, bool Suspender, string? Motivo);
public sealed record Reativacao(string? Nome);

/// <param name="PerdaMedia">Em centésimos de peão por lance.</param>
/// <param name="Acerto">Fração dos lances iguais à primeira escolha do motor.</param>
public sealed record ResumoDaAnalise(int Partidas, int Lances, double PerdaMedia, double Acerto)
{
    /// <summary>
    /// Nem os melhores do mundo mantêm isto por muitas partidas. É só um sinal: quem decide é a moderação.
    /// </summary>
    public bool Suspeita => Partidas >= 5 && Lances >= 100 && PerdaMedia <= 15 && Acerto >= 0.65;
}

public sealed record DenunciaDoCaso(string? Partida, string Autor, MotivoDaDenuncia Motivo, string? Detalhe,
    IReadOnlyList<FalaDenunciada>? Trecho, DateTimeOffset CriadaEm);
public sealed record Caso(string Nome, DateTimeOffset CriadoEm, ResumoDaAnalise? Analise, bool Suspeita, IReadOnlyList<DenunciaDoCaso> Denuncias);
public sealed record Suspenso(string Nome, string Motivo, DateTimeOffset Desde);
public sealed record PainelDaModeracao(IReadOnlyList<Caso> Casos, IReadOnlyList<Suspenso> Suspensos);

public static class ModeracaoEndpoints
{
    private const int DenunciasPorDia = 10;
    private const int MensagensNoTrecho = 20;
    private static readonly TimeSpan JanelaDaAnalise = TimeSpan.FromDays(30);

    public static void MapearModeracao(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/denuncias", DenunciarAsync).RequireAuthorization();

        var grupo = app.MapGroup("/api/moderacao").RequireAuthorization().SoModeracao();

        grupo.MapGet("/", MontarPainelAsync);

        grupo.MapPost("/decidir", async (Decisao d, ClaimsPrincipal eu, Banco db, TimeProvider relogio, ILogger<Denuncia> log) =>
        {
            string motivo = d.Motivo?.Trim() ?? "";
            if (d.Suspender && motivo.Length is 0 or > 200)
            {
                return Erro("Explique o motivo em até 200 caracteres; o jogador vai ler.");
            }
            if (await BuscarAsync(db, d.Nome) is not { } usuario)
            {
                return Results.NotFound();
            }
            if (usuario.Id == MeuId(eu))
            {
                return Erro("Outra pessoa da moderação precisa decidir o seu caso.");
            }
            if (d.Suspender && usuario.Moderador)
            {
                return Erro("Moderadores não podem ser suspensos por aqui.");
            }
            DateTimeOffset agora = relogio.GetUtcNow();
            usuario.RevisadoEm = agora;
            if (d.Suspender)
            {
                usuario.SuspensoEm = agora;
                usuario.MotivoDaSuspensao = motivo;
            }
            await using var transacao = await db.Database.BeginTransactionAsync();
            await db.SaveChangesAsync();
            await db.Denuncias.Where(x => x.AcusadoId == usuario.Id && x.ResolvidaEm == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.ResolvidaEm, agora));
            await transacao.CommitAsync();
            log.LogInformation("Moderação: {Moderador} {Decisao} {Usuario}", MeuId(eu),
                d.Suspender ? "suspendeu" : "arquivou o caso de", usuario.Id);
            return Results.NoContent();
        });

        grupo.MapPost("/reativar", async (Reativacao r, ClaimsPrincipal eu, Banco db, ILogger<Denuncia> log) =>
        {
            if (await BuscarAsync(db, r.Nome) is not { SuspensoEm: not null } usuario)
            {
                return Results.NotFound();
            }
            usuario.SuspensoEm = null;
            usuario.MotivoDaSuspensao = null;
            await db.SaveChangesAsync();
            log.LogInformation("Moderação: {Moderador} reativou {Usuario}", MeuId(eu), usuario.Id);
            return Results.NoContent();
        });
    }

    /// <summary>Para os outros, é como se a rota não existisse.</summary>
    internal static RouteGroupBuilder SoModeracao(this RouteGroupBuilder grupo) =>
        grupo.AddEndpointFilter(async (contexto, proximo) =>
        {
            // Consulta o banco a cada pedido: perder a função vale na hora.
            HttpContext http = contexto.HttpContext;
            string eu = MeuId(http.User);
            bool moderador = await http.RequestServices.GetRequiredService<Banco>().Users
                .AnyAsync(u => u.Id == eu && u.Moderador);
            return moderador ? await proximo(contexto) : Results.NotFound();
        });

    private static async Task<IResult> DenunciarAsync(NovaDenuncia nova, ClaimsPrincipal principal, Banco db, TimeProvider relogio)
    {
        string eu = MeuId(principal);
        string? detalhe = string.IsNullOrWhiteSpace(nova.Detalhe) ? null : nova.Detalhe.Trim();
        if (detalhe?.Length > Denuncia.TamanhoDoDetalhe || !Enum.IsDefined(nova.Motivo))
        {
            return Erro($"Escreva até {Denuncia.TamanhoDoDetalhe} caracteres.");
        }
        string? acusado;
        List<FalaDenunciada>? trecho = null;
        if (nova.Conversa != null)
        {
            acusado = (await BuscarAsync(db, nova.Conversa))?.Id;
            if (acusado == null || !await db.Mensagens.AnyAsync(m => m.AutorId == acusado && m.ParaId == eu))
            {
                return Erro("Essa pessoa não mandou mensagens para você.");
            }
            if (await db.Denuncias.AnyAsync(d => d.AutorId == eu && d.AcusadoId == acusado && d.PartidaId == null && d.ResolvidaEm == null))
            {
                return Erro("Você já denunciou esta conversa. A moderação vai avaliar.");
            }
            trecho = await db.Mensagens.Entre(eu, acusado).OrderByDescending(m => m.Id).Take(MensagensNoTrecho)
                .Select(m => new FalaDenunciada(m.Autor.UserName!, m.Texto)).ToListAsync();
            trecho.Reverse();
        }
        else
        {
            PartidaOnline? partida = await db.Partidas.AsNoTracking().SingleOrDefaultAsync(p => p.Id == nova.Partida
                && (p.BrancasId == eu || p.PretasId == eu) && p.BrancasId != null && p.PretasId != null);
            if (partida == null)
            {
                return Erro("Você só pode denunciar quem jogou com você.");
            }
            acusado = partida.BrancasId == eu ? partida.PretasId! : partida.BrancasId!;
        }
        DateTimeOffset agora = relogio.GetUtcNow();
        DateTimeOffset ontem = agora - TimeSpan.FromDays(1);
        if (await db.Denuncias.CountAsync(d => d.AutorId == eu && d.CriadaEm > ontem) >= DenunciasPorDia)
        {
            return Erro("Você já fez muitas denúncias hoje. Tente de novo amanhã.");
        }

        db.Denuncias.Add(new Denuncia
        {
            PartidaId = nova.Conversa == null ? nova.Partida : null,
            Trecho = trecho,
            AutorId = eu,
            AcusadoId = acusado,
            Motivo = nova.Motivo,
            Detalhe = detalhe,
            CriadaEm = agora
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Erro("Você já denunciou esta partida.");
        }
        return Results.NoContent();
    }

    /// <summary>
    /// Quem tem denúncia aberta ou análise suspeita, dos sinais mais fortes para os mais fracos. O caso
    /// de quem está olhando fica de fora, para não mostrar quem o denunciou.
    /// </summary>
    private static async Task<PainelDaModeracao> MontarPainelAsync(ClaimsPrincipal principal, Banco db, TimeProvider relogio)
    {
        string eu = MeuId(principal);
        DateTimeOffset limite = relogio.GetUtcNow() - JanelaDaAnalise;
        var lados = db.Analises.Join(db.Partidas, a => a.PartidaId, p => p.Id, (a, p) => new { a, p })
            .Where(x => x.p.TerminadaEm > limite);
        var somas = await lados
            .Select(x => new { Id = x.p.BrancasId!, Em = x.p.TerminadaEm, L = x.a.BrancasLances, P = x.a.BrancasPerda, A = x.a.BrancasAcertos })
            .Concat(lados.Select(x => new { Id = x.p.PretasId!, Em = x.p.TerminadaEm, L = x.a.PretasLances, P = x.a.PretasPerda, A = x.a.PretasAcertos }))
            .Where(x => x.L > 0)
            .Join(db.Users, x => x.Id, u => u.Id, (x, u) => new { x, u.RevisadoEm })
            .Where(x => x.RevisadoEm == null || x.x.Em > x.RevisadoEm)
            .GroupBy(x => x.x.Id)
            .Select(g => new { g.Key, Partidas = g.Count(), L = g.Sum(x => x.x.L), P = g.Sum(x => x.x.P), A = g.Sum(x => x.x.A) })
            .ToListAsync();
        Dictionary<string, ResumoDaAnalise> analises = somas.ToDictionary(s => s.Key,
            s => new ResumoDaAnalise(s.Partidas, s.L, (double)s.P / s.L, (double)s.A / s.L));

        List<Denuncia> denuncias = await db.Denuncias.AsNoTracking().Include(d => d.Autor)
            .Where(d => d.ResolvidaEm == null).OrderBy(d => d.CriadaEm).ToListAsync();
        var porAcusado = denuncias.ToLookup(d => d.AcusadoId);

        string[] ids = [.. porAcusado.Select(g => g.Key)
            .Union(analises.Where(a => a.Value.Suspeita).Select(a => a.Key))];
        List<Usuario> usuarios = await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id) && u.Id != eu && u.SuspensoEm == null && u.ExcluidoEm == null).ToListAsync();

        var casos = usuarios.Select(u =>
        {
            ResumoDaAnalise? analise = analises.GetValueOrDefault(u.Id);
            return new Caso(u.UserName!, u.CriadoEm, analise, analise?.Suspeita == true,
                [.. porAcusado[u.Id].Select(d => new DenunciaDoCaso(d.PartidaId, d.Autor.UserName!, d.Motivo, d.Detalhe, d.Trecho, d.CriadaEm))]);
        });
        List<Suspenso> suspensos = await db.Users
            .Where(u => u.SuspensoEm != null && u.ExcluidoEm == null).OrderByDescending(u => u.SuspensoEm)
            .Select(u => new Suspenso(u.UserName!, u.MotivoDaSuspensao!, u.SuspensoEm!.Value)).ToListAsync();
        return new PainelDaModeracao(
            [.. casos.OrderByDescending(c => c.Suspeita).ThenByDescending(c => c.Denuncias.Count)], suspensos);
    }

    private static Task<Usuario?> BuscarAsync(Banco db, string? nome)
    {
        string normalizado = nome?.ToUpperInvariant() ?? "";
        return db.Users.SingleOrDefaultAsync(u => u.NormalizedUserName == normalizado && u.ExcluidoEm == null);
    }

    private static string MeuId(ClaimsPrincipal eu) => eu.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private static IResult Erro(string mensagem) =>
        Results.Problem(title: mensagem, statusCode: StatusCodes.Status400BadRequest);
}
