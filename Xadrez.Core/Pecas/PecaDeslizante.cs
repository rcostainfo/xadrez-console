namespace Xadrez.Core.Pecas;

/// <summary>Peça que anda em linha reta até encontrar um obstáculo: torre, bispo e dama.</summary>
public abstract class PecaDeslizante(Cor cor) : Peca(cor)
{
    protected static readonly (int Linhas, int Colunas)[] Retas = [(-1, 0), (1, 0), (0, -1), (0, 1)];
    protected static readonly (int Linhas, int Colunas)[] Diagonais = [(-1, -1), (-1, 1), (1, -1), (1, 1)];

    protected abstract (int Linhas, int Colunas)[] Direcoes { get; }

    public override IEnumerable<Posicao> CasasAtacadas(Tabuleiro tabuleiro, Posicao origem)
    {
        foreach (var (linhas, colunas) in Direcoes)
        {
            Posicao? casa = origem.Deslocar(linhas, colunas);
            while (casa is { } atual)
            {
                yield return atual;
                if (tabuleiro[atual] != null)
                {
                    break;
                }
                casa = atual.Deslocar(linhas, colunas);
            }
        }
    }
}
