using Xadrez.Servidor.Contas;

namespace Xadrez.Servidor.Amigos;

/// <summary>
/// Amizade, ou pedido enquanto AceitaEm for null. O par fica sempre na mesma ordem, então a chave do
/// banco impede dois pedidos cruzados.
/// </summary>
public sealed class Amizade
{
    public string MenorId { get; private set; } = null!;
    public string MaiorId { get; private set; } = null!;
    public Usuario Menor { get; private set; } = null!;
    public Usuario Maior { get; private set; } = null!;

    /// <summary>Quem fez o pedido.</summary>
    public string AutorId { get; private set; } = null!;
    public DateTimeOffset CriadaEm { get; private set; }
    public DateTimeOffset? AceitaEm { get; set; }

    public static Amizade Pedir(string autorId, string outroId, DateTimeOffset agora)
    {
        var (menor, maior) = Par(autorId, outroId);
        return new Amizade { MenorId = menor, MaiorId = maior, AutorId = autorId, CriadaEm = agora };
    }

    public static (string Menor, string Maior) Par(string a, string b) =>
        string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
}

/// <summary>Quem foi bloqueado não pode pedir amizade nem desafiar.</summary>
public sealed class Bloqueio
{
    public required string AutorId { get; init; }
    public required string BloqueadoId { get; init; }
    public Usuario Bloqueado { get; private set; } = null!;
}
