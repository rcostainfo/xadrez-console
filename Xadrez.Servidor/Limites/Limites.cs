using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Xadrez.Servidor.Limites;

/// <summary>Seção "Limites" da configuração. Folgados para quem joga, apertados para um programa.</summary>
public sealed class OpcoesDeLimites
{
    /// <summary>Tentativas de login, cadastro e afins, por endereço.</summary>
    public int ContaPorMinuto { get; set; } = 10;

    /// <summary>Todos os pedidos à API e aberturas de conexão, por jogador ou, sem conta, por endereço.</summary>
    public int PedidosPorMinuto { get; set; } = 300;

    /// <summary>Sorteio de problemas, que percorre o acervo inteiro.</summary>
    public int SorteiosPorMinuto { get; set; } = 30;

    /// <summary>Convites, desafios e ações de amizade, que gravam no banco e avisam outras pessoas.</summary>
    public int AcoesSeguidas { get; set; } = 30;
    public int AcoesPorMinuto { get; set; } = 6;

    /// <summary>Chamadas numa conexão em tempo real.</summary>
    public int ChamadasSeguidas { get; set; } = 30;
    public int ChamadasPorSegundo { get; set; } = 5;

    public int ConexoesPorJogador { get; set; } = 30;
}

public static class LimitesDeUso
{
    public const string Conta = "conta";
    public const string Sorteio = "sorteio";
    public const string Acoes = "acoes";

    public static void Configurar(RateLimiterOptions o, OpcoesDeLimites opcoes)
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            http.Request.Path.StartsWithSegments("/api") || http.Request.Path.StartsWithSegments("/hub")
                || http.Request.Path.StartsWithSegments("/saude")
                ? PorMinuto(Quem(http), opcoes.PedidosPorMinuto)
                : RateLimitPartition.GetNoLimiter("arquivos do site"));
        // Pelo endereço mesmo com a sessão aberta: criar contas não pode render mais tentativas.
        o.AddPolicy(Conta, http => PorMinuto(Endereco(http.Connection.RemoteIpAddress), opcoes.ContaPorMinuto));
        o.AddPolicy(Sorteio, http => PorMinuto(Quem(http), opcoes.SorteiosPorMinuto));
        o.AddPolicy(Acoes, http => RateLimitPartition.GetTokenBucketLimiter(Quem(http), _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = opcoes.AcoesSeguidas,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = TimeSpan.FromMinutes(1) / opcoes.AcoesPorMinuto
        }));
    }

    private static RateLimitPartition<string> PorMinuto(string quem, int limite) => RateLimitPartition.GetFixedWindowLimiter(
        quem, _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = TimeSpan.FromMinutes(1) });

    private static string Quem(HttpContext http) =>
        http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Endereco(http.Connection.RemoteIpAddress);

    /// <summary>Em IPv6 cada cliente recebe uma faixa /64 inteira, então é ela que conta.</summary>
    internal static string Endereco(IPAddress? ip)
    {
        if (ip is not { AddressFamily: AddressFamily.InterNetworkV6 })
        {
            return ip?.ToString() ?? "";
        }
        return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : new IPAddress([.. ip.GetAddressBytes()[..8], .. new byte[8]]).ToString();
    }
}
