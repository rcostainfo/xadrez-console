namespace Xadrez.Core.Tests;

/// <summary>
/// Perft: conta todas as sequências de lances legais até uma profundidade e compara
/// com valores de referência conhecidos (chessprogramming.org/Perft_Results).
/// </summary>
public class PerftTests
{
    [Theory]
    [InlineData(Fen.Inicial, 20, 400, 8902, 197281)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 48, 2039, 97862)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 14, 191, 2812, 43238)]
    [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 6, 264, 9467)]
    [InlineData("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 44, 1486, 62379)]
    [InlineData("r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10", 46, 2079, 89890)]
    public void ContagemBateComAReferencia(string fen, params int[] esperados)
    {
        Situacao situacao = Fen.Ler(fen);
        for (int i = 0; i < esperados.Length; i++)
        {
            Assert.Equal(esperados[i], Contar(situacao, i + 1));
        }
    }

    private static int Contar(Situacao situacao, int profundidade) => profundidade == 1
        ? situacao.LancesLegais.Count
        : situacao.LancesLegais.Sum(l => Contar(situacao.Aplicar(l), profundidade - 1));
}
