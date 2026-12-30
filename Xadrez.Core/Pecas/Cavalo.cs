namespace Xadrez.Core.Pecas;

public sealed class Cavalo(Cor cor) : Peca(cor)
{
    private static readonly (int Linhas, int Colunas)[] Saltos =
        [(-2, -1), (-2, 1), (-1, -2), (-1, 2), (1, -2), (1, 2), (2, -1), (2, 1)];

    public override TipoPeca Tipo => TipoPeca.Cavalo;

    public override IEnumerable<Posicao> CasasAtacadas(Tabuleiro tabuleiro, Posicao origem)
    {
        foreach (var (linhas, colunas) in Saltos)
        {
            if (origem.Deslocar(linhas, colunas) is { } casa)
            {
                yield return casa;
            }
        }
    }
}
