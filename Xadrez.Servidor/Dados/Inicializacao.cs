using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Problemas;

namespace Xadrez.Servidor.Dados;

/// <summary>Atualiza o banco e retoma as partidas antes de o servidor aceitar conexões.</summary>
public sealed class Inicializacao(IDbContextFactory<Banco> banco, GerenciadorDePartidas partidas) : IHostedService
{
    public async Task StartAsync(CancellationToken cancelamento)
    {
        await using (Banco db = await banco.CreateDbContextAsync(cancelamento))
        {
            await db.Database.MigrateAsync(cancelamento);
            await Acervo.CarregarAsync(db, cancelamento);
        }
        await partidas.RetomarAsync(cancelamento);
    }

    public Task StopAsync(CancellationToken cancelamento) => Task.CompletedTask;
}
