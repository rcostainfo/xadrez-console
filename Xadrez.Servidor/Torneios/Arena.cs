using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Torneios;

/// <summary>
/// Sabe quem está com a página de cada torneio aberta e, a cada segundo, forma partidas entre os
/// inscritos que estão livres. Pressupõe um único processo de servidor.
/// </summary>
public sealed class Arena(
    IDbContextFactory<Banco> banco,
    GerenciadorDePartidas partidas,
    Classificacoes classificacoes,
    IHubContext<TorneioHub> hub,
    TimeProvider relogio,
    ILogger<Arena> log) : BackgroundService
{
    private readonly Dictionary<int, Salao> _saloes = [];
    private readonly Lock _trava = new();

    private sealed class Salao
    {
        public readonly Dictionary<string, (HashSet<string> Conexoes, DateTimeOffset Desde)> Presentes = [];
        public FaseDoTorneio? Fase;
        public bool Mudou;
    }

    public static string Grupo(int torneioId) => $"torneio {torneioId}";

    public void Entrar(int torneioId, string usuarioId, string conexaoId)
    {
        lock (_trava)
        {
            if (!_saloes.TryGetValue(torneioId, out Salao? salao))
            {
                _saloes[torneioId] = salao = new Salao();
            }
            if (!salao.Presentes.TryGetValue(usuarioId, out var presenca))
            {
                salao.Presentes[usuarioId] = presenca = ([], relogio.GetUtcNow());
            }
            presenca.Conexoes.Add(conexaoId);
        }
    }

    public void Sair(int torneioId, string usuarioId, string conexaoId)
    {
        lock (_trava)
        {
            if (_saloes.TryGetValue(torneioId, out Salao? salao)
                && salao.Presentes.TryGetValue(usuarioId, out var presenca)
                && presenca.Conexoes.Remove(conexaoId) && presenca.Conexoes.Count == 0)
            {
                salao.Presentes.Remove(usuarioId);
                if (salao.Presentes.Count == 0)
                {
                    _saloes.Remove(torneioId);
                }
            }
        }
    }

    /// <summary>Quem está na página busca a classificação de novo, no máximo uma vez por segundo.</summary>
    public void Mudou(int torneioId)
    {
        lock (_trava)
        {
            if (_saloes.TryGetValue(torneioId, out Salao? salao))
            {
                salao.Mudou = true;
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        partidas.TerminouNoTorneio += Mudou;
        using var ritmo = new PeriodicTimer(TimeSpan.FromSeconds(1), relogio);
        try
        {
            while (await ritmo.WaitForNextTickAsync(cancelamento))
            {
                try
                {
                    await AtualizarAsync(cancelamento);
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    log.LogError(e, "Falha ao atualizar os torneios");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // O servidor está desligando.
        }
        finally
        {
            partidas.TerminouNoTorneio -= Mudou;
        }
    }

    private async Task AtualizarAsync(CancellationToken cancelamento)
    {
        int[] ids;
        lock (_trava)
        {
            ids = [.. _saloes.Keys];
        }
        if (ids.Length == 0)
        {
            return;
        }

        await using Banco db = await banco.CreateDbContextAsync(cancelamento);
        foreach (Torneio torneio in await db.Torneios.AsNoTracking().Where(t => ids.Contains(t.Id)).ToListAsync(cancelamento))
        {
            FaseDoTorneio fase = torneio.FaseEm(relogio.GetUtcNow());
            Dictionary<string, DateTimeOffset> presentes;
            lock (_trava)
            {
                if (!_saloes.TryGetValue(torneio.Id, out Salao? salao))
                {
                    continue;
                }
                salao.Mudou |= salao.Fase != null && salao.Fase != fase;
                salao.Fase = fase;
                presentes = salao.Presentes.ToDictionary(p => p.Key, p => p.Value.Desde);
            }
            if (fase == FaseDoTorneio.EmAndamento && presentes.Count > 1)
            {
                await EmparelharAsync(db, torneio, presentes, cancelamento);
            }

            bool avisar;
            lock (_trava)
            {
                avisar = _saloes.TryGetValue(torneio.Id, out Salao? salao) && salao.Mudou;
                if (avisar)
                {
                    salao!.Mudou = false;
                }
            }
            if (avisar)
            {
                classificacoes.Esquecer(torneio.Id);
                _ = hub.Clients.Group(Grupo(torneio.Id)).SendAsync("mudou", CancellationToken.None);
            }
        }
    }

    private async Task EmparelharAsync(Banco db, Torneio torneio, Dictionary<string, DateTimeOffset> presentes,
        CancellationToken cancelamento)
    {
        string[] ids = [.. presentes.Keys];
        List<string> livres = await db.Inscricoes
            .Where(i => i.TorneioId == torneio.Id && !i.Pausada && ids.Contains(i.UsuarioId)
                && i.Usuario.SuspensoEm == null && i.Usuario.ExcluidoEm == null
                && !db.Partidas.Any(p => p.Status == StatusDaPartida.EmAndamento
                    && (p.BrancasId == i.UsuarioId || p.PretasId == i.UsuarioId)))
            .Select(i => i.UsuarioId)
            .ToListAsync(cancelamento);
        if (livres.Count < 2)
        {
            return;
        }

        List<PartidaDoTorneio> feitas = await db.PartidasDoTorneioAsync(torneio);
        Dictionary<string, Pontuacao> placar = Placar.Somar(feitas);
        var ultimas = new Dictionary<string, (string Adversario, Cor Cor)>();
        foreach (PartidaDoTorneio p in feitas)
        {
            ultimas[p.BrancasId] = (p.PretasId, Cor.Branca);
            ultimas[p.PretasId] = (p.BrancasId, Cor.Preta);
        }
        Categoria categoria = torneio.Categoria;
        Dictionary<string, double> ratings = await db.Ratings
            .Where(r => r.Categoria == categoria && livres.Contains(r.UsuarioId))
            .ToDictionaryAsync(r => r.UsuarioId, r => r.Valor, cancelamento);

        var esperando = livres.Select(id =>
        {
            bool jogou = ultimas.TryGetValue(id, out var ultima);
            return new Esperando(id, placar.GetValueOrDefault(id)?.Pontos ?? 0,
                ratings.GetValueOrDefault(id, Forca.Inicial.Valor), presentes[id],
                jogou ? ultima.Adversario : null, jogou ? ultima.Cor : null);
        });
        foreach (var (brancas, pretas) in Pareamento.Formar(esperando, relogio.GetUtcNow()))
        {
            try
            {
                string id = await partidas.CriarRanqueadaAsync(brancas, pretas, TimeSpan.FromMinutes(torneio.Minutos),
                    TimeSpan.FromSeconds(torneio.Incremento), torneio.Id);
                _ = hub.Clients.Users(brancas, pretas).SendAsync("partida", id, CancellationToken.None);
                Mudou(torneio.Id);
            }
            catch (Exception e)
            {
                log.LogError(e, "Falha ao criar partida do torneio {Id}", torneio.Id);
            }
        }
    }
}
