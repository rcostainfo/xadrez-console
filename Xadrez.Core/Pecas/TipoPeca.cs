namespace Xadrez.Core.Pecas;

public enum TipoPeca
{
    Peao,
    Cavalo,
    Bispo,
    Torre,
    Dama,
    Rei
}

public static class TipoPecaExtensions
{
    /// <summary>Letra internacional da peça (P, N, B, R, Q, K), usada em FEN e PGN.</summary>
    public static char Letra(this TipoPeca tipo) => "PNBRQK"[(int)tipo];
}
