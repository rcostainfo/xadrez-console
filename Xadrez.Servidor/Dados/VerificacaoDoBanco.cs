using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Xadrez.Servidor.Dados;

/// <summary>Usada por /saude: o servidor só está bem se consegue consultar o banco.</summary>
public sealed class VerificacaoDoBanco(IDbContextFactory<Banco> banco) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto, CancellationToken cancelamento = default)
    {
        await using Banco db = await banco.CreateDbContextAsync(cancelamento);
        return await db.Database.CanConnectAsync(cancelamento)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Banco inacessível.");
    }
}
