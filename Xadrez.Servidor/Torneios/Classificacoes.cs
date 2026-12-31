using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Torneios;

/// <summary>O que a página de um torneio mostra a todos; o que muda de pessoa para pessoa sai de Inscritos e PartidaDe.</summary>
/// <param name="Inscritos">Ids de quem recebe partidas; sem quem saiu no meio.</param>
/// <param name="PartidaDe">Partida em andamento de cada jogador, pelo id dele.</param>
public sealed record RetratoDoTorneio(Torneio Torneio, IReadOnlyList<Classificado> Classificacao,
    IReadOnlySet<string> Inscritos, IReadOnlyDictionary<string, string> PartidaDe);

/// <summary>
/// Guarda a classificação por até um segundo. Quando ela muda, todos que estão na página a buscam ao
/// mesmo tempo, e sem isto a conta seria refeita para cada um.
/// </summary>
public sealed class Classificacoes(IDbContextFactory<Banco> banco, TimeProvider relogio)
{
    private static readonly TimeSpan Validade = TimeSpan.FromSeconds(1);

    private readonly Dictionary<int, (Task<RetratoDoTorneio?> Conta, DateTimeOffset Desde)> _guardadas = [];
    private readonly Lock _trava = new();

    /// <summary>Null se o torneio não existe.</summary>
    public Task<RetratoDoTorneio?> VerAsync(int torneioId)
    {
        DateTimeOffset agora = relogio.GetUtcNow();
        lock (_trava)
        {
            if (_guardadas.TryGetValue(torneioId, out var guardada) && Vale(guardada))
            {
                return guardada.Conta;
            }
            foreach (int id in _guardadas.Where(g => !Vale(g.Value)).Select(g => g.Key).ToList())
            {
                _guardadas.Remove(id);
            }
            // Task.Run: nada da conta pode rodar com a trava fechada.
            Task<RetratoDoTorneio?> conta = Task.Run(() => CalcularAsync(torneioId));
            _guardadas[torneioId] = (conta, agora);
            return conta;
        }

        bool Vale((Task<RetratoDoTorneio?> Conta, DateTimeOffset Desde) g) =>
            agora - g.Desde < Validade && !g.Conta.IsFaulted;
    }

    /// <summary>Quem pedir a partir de agora recebe uma conta nova, mesmo que outra ainda esteja em curso.</summary>
    public void Esquecer(int torneioId)
    {
        lock (_trava)
        {
            _guardadas.Remove(torneioId);
        }
    }

    private async Task<RetratoDoTorneio?> CalcularAsync(int torneioId)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        if (await db.Torneios.AsNoTracking().SingleOrDefaultAsync(t => t.Id == torneioId) is not { } torneio)
        {
            return null;
        }
        // Quem foi suspenso sai da classificação, como no ranking.
        var inscritos = await db.Inscricoes
            .Where(i => i.TorneioId == torneioId && i.Usuario.SuspensoEm == null)
            .OrderBy(i => i.CriadaEm)
            .Select(i => new { i.UsuarioId, i.Usuario.UserName, i.Pausada })
            .ToListAsync();
        var emJogo = await db.Partidas
            .Where(p => p.TorneioId == torneioId && p.Status == StatusDaPartida.EmAndamento)
            .Select(p => new { p.Id, p.BrancasId, p.PretasId })
            .ToListAsync();
        var partidaDe = emJogo.SelectMany(p => new[] { KeyValuePair.Create(p.BrancasId!, p.Id), KeyValuePair.Create(p.PretasId!, p.Id) })
            .ToDictionary();
        Dictionary<string, Pontuacao> placar = Placar.Somar(await db.PartidasDoTorneioAsync(torneio));

        var classificacao = inscritos
            .Select(i => (i.UserName, Id: i.UsuarioId, P: placar.GetValueOrDefault(i.UsuarioId) ?? new Pontuacao()))
            .OrderByDescending(x => x.P.Pontos).ThenByDescending(x => x.P.Vitorias).ThenBy(x => x.P.Derrotas)
            .Select(x => new Classificado(x.UserName!, x.P.Pontos, x.P.Vitorias, x.P.Empates, x.P.Derrotas,
                partidaDe.GetValueOrDefault(x.Id)));
        return new RetratoDoTorneio(torneio, [.. classificacao],
            inscritos.Where(i => !i.Pausada).Select(i => i.UsuarioId).ToHashSet(), partidaDe);
    }
}
