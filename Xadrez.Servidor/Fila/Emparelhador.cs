using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Fila;

/// <summary>Mantém a fila na memória e, a cada segundo, transforma os pares formados em partidas.</summary>
public sealed class Emparelhador(
    IDbContextFactory<Banco> banco,
    GerenciadorDePartidas partidas,
    IHubContext<FilaHub> hub,
    TimeProvider relogio,
    ILogger<Emparelhador> log) : BackgroundService
{
    private readonly FilaDeEspera _fila = new();
    private readonly Lock _trava = new();

    /// <param name="saiu">Cancelado quando a conexão cai, para ninguém ficar na fila depois de ir embora.</param>
    public async Task ProcurarAsync(string usuarioId, string conexaoId, Ritmo ritmo, CancellationToken saiu)
    {
        if (!Ritmo.Ranqueados.Contains(ritmo))
        {
            throw new XadrezException("Esse ritmo não está disponível em partidas ranqueadas.");
        }

        Forca forca;
        await using (Banco db = await banco.CreateDbContextAsync(saiu))
        {
            (await db.Users.AsNoTracking().SingleAsync(u => u.Id == usuarioId, saiu)).ExigirLiberado();
            bool jogando = await db.Partidas.AnyAsync(p => p.Status == StatusDaPartida.EmAndamento
                && (p.BrancasId == usuarioId || p.PretasId == usuarioId), saiu);
            if (jogando)
            {
                throw new XadrezException("Termine sua partida em andamento antes de procurar outra.");
            }
            forca = await db.ForcaDeAsync(usuarioId, CategoriaDe(ritmo));
        }

        Candidato? anterior;
        lock (_trava)
        {
            if (saiu.IsCancellationRequested)
            {
                return;
            }
            anterior = _fila.Entrar(new Candidato(usuarioId, conexaoId, ritmo, forca.Valor, relogio.GetUtcNow()));
        }
        if (anterior != null && anterior.ConexaoId != conexaoId)
        {
            await hub.Clients.Client(anterior.ConexaoId).SendAsync("substituida", CancellationToken.None);
        }
    }

    public void Sair(string conexaoId)
    {
        lock (_trava)
        {
            _fila.Sair(conexaoId);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        using var ritmo = new PeriodicTimer(TimeSpan.FromSeconds(1), relogio);
        try
        {
            while (await ritmo.WaitForNextTickAsync(cancelamento))
            {
                List<(Candidato, Candidato)> pares;
                lock (_trava)
                {
                    pares = _fila.Emparelhar(relogio.GetUtcNow());
                }
                foreach (var (a, b) in pares)
                {
                    await CriarPartidaAsync(a, b);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // O servidor está desligando.
        }
    }

    private async Task CriarPartidaAsync(Candidato a, Candidato b)
    {
        string[] conexoes = [a.ConexaoId, b.ConexaoId];
        try
        {
            var (brancas, pretas) = Random.Shared.Next(2) == 0 ? (a, b) : (b, a);
            string id = await partidas.CriarRanqueadaAsync(brancas.UsuarioId, pretas.UsuarioId,
                TimeSpan.FromMinutes(a.Ritmo.Minutos), TimeSpan.FromSeconds(a.Ritmo.Incremento));
            await hub.Clients.Clients(conexoes).SendAsync("encontrada", id, CancellationToken.None);
        }
        catch (Exception e)
        {
            log.LogError(e, "Falha ao criar partida ranqueada");
            await hub.Clients.Clients(conexoes).SendAsync("falhou", CancellationToken.None);
        }
    }

    private static Categoria CategoriaDe(Ritmo r) =>
        Categorias.De(TimeSpan.FromMinutes(r.Minutos), TimeSpan.FromSeconds(r.Incremento));
}
