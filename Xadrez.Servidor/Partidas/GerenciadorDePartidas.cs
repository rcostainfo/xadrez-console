using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Partidas;

/// <summary>
/// Mantém na memória as partidas em uso. Cada mudança acontece com a partida travada, é gravada no
/// banco e só então transmitida. Pressupõe um único processo de servidor.
/// </summary>
public sealed class GerenciadorDePartidas(
    IDbContextFactory<Banco> banco,
    IHubContext<PartidaHub> hub,
    Avisos avisos,
    TimeProvider relogio,
    ILogger<GerenciadorDePartidas> log)
{
    private const int MaximoDeConvites = 5;
    private const int MaximoDeFrases = 20;
    private static readonly TimeSpan PausaEntreFrases = TimeSpan.FromSeconds(3);

    private readonly ConcurrentDictionary<string, Sala> _salas = new();

    /// <summary>Avisa, com o id do torneio, que uma partida dele terminou e já está gravada.</summary>
    public event Action<int>? TerminouNoTorneio;

    private sealed class Sala
    {
        public readonly SemaphoreSlim Trava = new(1, 1);
        public readonly Dictionary<string, HashSet<string>> ConexoesPorUsuario = [];
        public readonly Dictionary<string, (int Ditas, DateTimeOffset Ultima)> FrasesPorUsuario = [];
        public PartidaOnline? Partida;
        public ITimer? Alarme;

        /// <summary>Já saiu da memória; quem esperava pela trava precisa buscar outra sala.</summary>
        public bool Descartada;
    }

    /// <param name="convidadoId">Num desafio, a única pessoa que pode aceitar.</param>
    public async Task<string> CriarAsync(string usuarioId, NovaPartida nova, string? convidadoId = null)
    {
        if (nova.Minutos is < 1 or > 180 || nova.Incremento is < 0 or > 60)
        {
            throw new XadrezException("Escolha de 1 a 180 minutos e incremento de até 60 segundos.");
        }
        DateTimeOffset agora = relogio.GetUtcNow();
        DateTimeOffset limite = agora - PartidaOnline.ValidadeDoConvite;
        await using Banco db = await banco.CreateDbContextAsync();
        int abertos = await db.Partidas.CountAsync(p =>
            p.CriadorId == usuarioId && p.Status == StatusDaPartida.Aguardando && p.CriadaEm > limite);
        if (abertos >= MaximoDeConvites)
        {
            throw new XadrezException($"Você já tem {MaximoDeConvites} convites abertos. Cancele um deles.");
        }

        Usuario criador = await db.Users.SingleAsync(u => u.Id == usuarioId);
        criador.ExigirLiberado();
        Usuario? convidado = convidadoId == null ? null : await db.Users.SingleAsync(u => u.Id == convidadoId);
        Cor cor = nova.Cor ?? (Random.Shared.Next(2) == 0 ? Cor.Branca : Cor.Preta);
        var partida = PartidaOnline.Criar(criador, cor, TimeSpan.FromMinutes(nova.Minutos),
            TimeSpan.FromSeconds(nova.Incremento), agora, convidado);
        db.Partidas.Add(partida);
        await db.SaveChangesAsync();
        AvisarDoDesafio(partida);
        return partida.Id;
    }

    public async Task<string> CriarRanqueadaAsync(string brancasId, string pretasId, TimeSpan inicial, TimeSpan incremento,
        int? torneioId = null)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        Categoria categoria = Categorias.De(inicial, incremento);
        async Task<(Usuario, int)> Jogador(string id)
        {
            Usuario usuario = await db.Users.SingleAsync(u => u.Id == id);
            usuario.ExigirLiberado();
            return (usuario, Rating.Arredondar((await db.ForcaDeAsync(id, categoria)).Valor));
        }

        var partida = PartidaOnline.CriarRanqueada(await Jogador(brancasId), await Jogador(pretasId),
            inicial, incremento, relogio.GetUtcNow(), torneioId);
        db.Partidas.Add(partida);
        await db.SaveChangesAsync();

        // Já está em andamento: precisa do alarme mesmo que ninguém apareça.
        await ComSalaAsync(partida.Id, (sala, carregada) =>
        {
            Agendar(sala, carregada);
            return Task.CompletedTask;
        });
        return partida.Id;
    }

    public async Task EntrarAsync(string id, string usuarioId)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        Usuario usuario = await db.Users.AsNoTracking().SingleAsync(u => u.Id == usuarioId);
        usuario.ExigirLiberado();
        await AlterarAsync(id, (partida, agora) => partida.Entrar(usuario, agora));
    }

    /// <summary>Aplica uma ação à partida, grava e avisa quem acompanha.</summary>
    public Task AlterarAsync(string id, Action<PartidaOnline, DateTimeOffset> acao) =>
        ComSalaAsync(id, async (sala, partida) =>
        {
            DateTimeOffset agora = relogio.GetUtcNow();
            if (partida.VerificarTempo(agora))
            {
                // O tempo acabou antes desta ação: registra o fim e deixa a ação ser recusada.
                await GravarAsync(sala, partida);
                Transmitir(sala, partida);
            }
            bool eraConvite = partida.Status == StatusDaPartida.Aguardando;
            acao(partida, agora);
            await GravarAsync(sala, partida);
            Transmitir(sala, partida);
            if (eraConvite)
            {
                AvisarDoDesafio(partida);
            }
        });

    private void AvisarDoDesafio(PartidaOnline partida)
    {
        if (partida.ConvidadoId is { } convidado)
        {
            avisos.Avisar(convidado);
        }
    }

    public Task ConectarAsync(string id, string usuarioId, string conexaoId) =>
        ComSalaAsync(id, async (sala, partida) =>
        {
            if (partida.VerificarTempo(relogio.GetUtcNow()))
            {
                await GravarAsync(sala, partida);
            }
            if (!sala.ConexoesPorUsuario.TryGetValue(usuarioId, out HashSet<string>? conexoes))
            {
                sala.ConexoesPorUsuario[usuarioId] = conexoes = [];
            }
            conexoes.Add(conexaoId);
            await hub.Groups.AddToGroupAsync(conexaoId, id);
            Transmitir(sala, partida);
        });

    public Task DesconectarAsync(string id, string usuarioId, string conexaoId) =>
        ComSalaAsync(id, (sala, partida) =>
        {
            if (sala.ConexoesPorUsuario.TryGetValue(usuarioId, out HashSet<string>? conexoes)
                && conexoes.Remove(conexaoId) && conexoes.Count == 0)
            {
                sala.ConexoesPorUsuario.Remove(usuarioId);
                Transmitir(sala, partida);
            }
            return Task.CompletedTask;
        });

    public Task DizerAsync(string id, string usuarioId, Frase frase) =>
        ComSalaAsync(id, (sala, partida) =>
        {
            if (partida.CorDe(usuarioId) is not { } cor || partida.Brancas == null || partida.Pretas == null
                || !Enum.IsDefined(frase))
            {
                throw new XadrezException("Só quem está jogando manda mensagens.");
            }
            DateTimeOffset agora = relogio.GetUtcNow();
            var (ditas, ultima) = sala.FrasesPorUsuario.GetValueOrDefault(usuarioId);
            if (ditas >= MaximoDeFrases || agora - ultima < PausaEntreFrases)
            {
                throw new XadrezException(ditas >= MaximoDeFrases
                    ? "Você já mandou muitas mensagens nesta partida."
                    : "Espere um pouco antes de mandar outra.");
            }
            sala.FrasesPorUsuario[usuarioId] = (ditas + 1, agora);
            _ = hub.Clients.Group(id).SendAsync("frase", cor, frase);
            return Task.CompletedTask;
        });

    /// <summary>Recarrega as partidas que estavam em andamento quando o servidor parou.</summary>
    public async Task RetomarAsync(CancellationToken cancelamento)
    {
        await using Banco db = await banco.CreateDbContextAsync(cancelamento);
        List<string> ids = await db.Partidas
            .Where(p => p.Status == StatusDaPartida.EmAndamento)
            .Select(p => p.Id)
            .ToListAsync(cancelamento);
        foreach (string id in ids)
        {
            await ComSalaAsync(id, async (sala, partida) =>
            {
                partida.Retomar(relogio.GetUtcNow());
                await GravarAsync(sala, partida);
            });
        }
    }

    private async Task ComSalaAsync(string id, Func<Sala, PartidaOnline, Task> acao)
    {
        while (true)
        {
            Sala sala = _salas.GetOrAdd(id, _ => new Sala());
            await sala.Trava.WaitAsync();
            try
            {
                if (sala.Descartada)
                {
                    continue;
                }
                try
                {
                    sala.Partida ??= await CarregarAsync(id);
                    await acao(sala, sala.Partida);
                    return;
                }
                finally
                {
                    DescartarSeOciosa(id, sala);
                }
            }
            finally
            {
                sala.Trava.Release();
            }
        }
    }

    private async Task<PartidaOnline> CarregarAsync(string id)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        return await db.Partidas.AsNoTracking()
                   .Include(p => p.Brancas)
                   .Include(p => p.Pretas)
                   .Include(p => p.Convidado)
                   .SingleOrDefaultAsync(p => p.Id == id)
               ?? throw new XadrezException("Partida não encontrada.");
    }

    private async Task GravarAsync(Sala sala, PartidaOnline partida)
    {
        try
        {
            await using Banco db = await banco.CreateDbContextAsync();
            await using var transacao = await db.Database.BeginTransactionAsync();
            if (partida.FaltaAplicarRating)
            {
                await Ratings.AplicarAsync(db, partida, relogio.GetUtcNow());
            }
            // Entry marca só a partida; Update incluiria também os usuários ligados a ela.
            db.Entry(partida).State = EntityState.Modified;
            await db.SaveChangesAsync();
            await transacao.CommitAsync();
        }
        catch
        {
            // A memória ficou à frente do banco: na próxima vez, vale o que está gravado.
            sala.Partida = null;
            throw;
        }
        Agendar(sala, partida);
        if (partida is { TorneioId: { } torneio, Status: StatusDaPartida.Terminada })
        {
            TerminouNoTorneio?.Invoke(torneio);
        }
    }

    private void Agendar(Sala sala, PartidaOnline partida)
    {
        sala.Alarme?.Dispose();
        sala.Alarme = partida.ProximoPrazo(relogio.GetUtcNow()) is { } prazo
            ? relogio.CreateTimer(_ => _ = VerificarTempoAsync(partida.Id), null,
                prazo + TimeSpan.FromMilliseconds(5), Timeout.InfiniteTimeSpan)
            : null;
    }

    private async Task VerificarTempoAsync(string id)
    {
        try
        {
            await ComSalaAsync(id, async (sala, partida) =>
            {
                if (partida.VerificarTempo(relogio.GetUtcNow()))
                {
                    await GravarAsync(sala, partida);
                    Transmitir(sala, partida);
                }
                else
                {
                    // Um lance chegou junto com o alarme, ou a partida acabou de ser recarregada.
                    Agendar(sala, partida);
                }
            });
        }
        catch (Exception e)
        {
            log.LogError(e, "Falha ao verificar o tempo da partida {Id}", id);
            _ = Task.Delay(TimeSpan.FromSeconds(5), relogio).ContinueWith(_ => VerificarTempoAsync(id));
        }
    }

    // Não espera o envio: um cliente lento não pode segurar a partida. A ordem é mantida por conexão.
    private void Transmitir(Sala sala, PartidaOnline partida) =>
        _ = hub.Clients.Group(partida.Id).SendAsync("estado",
            EstadoPublico.De(partida, sala.ConexoesPorUsuario.ContainsKey, relogio.GetUtcNow()));

    private void DescartarSeOciosa(string id, Sala sala)
    {
        bool emUso = sala.ConexoesPorUsuario.Count > 0 || sala.Partida?.Status == StatusDaPartida.EmAndamento
            // Uma falha ao gravar limpa a partida, mas o alarme ainda precisa disparar.
            || (sala.Partida == null && sala.Alarme != null);
        if (!emUso)
        {
            sala.Descartada = true;
            sala.Alarme?.Dispose();
            _salas.TryRemove(id, out _);
        }
    }
}
