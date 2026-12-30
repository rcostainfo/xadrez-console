namespace Xadrez.Core.Pecas;

public sealed class Rei(Cor cor) : Peca(cor)
{
    public override TipoPeca Tipo => TipoPeca.Rei;

    public override IEnumerable<Posicao> CasasAtacadas(Tabuleiro tabuleiro, Posicao origem)
    {
        for (int linhas = -1; linhas <= 1; linhas++)
        {
            for (int colunas = -1; colunas <= 1; colunas++)
            {
                if ((linhas, colunas) != (0, 0) && origem.Deslocar(linhas, colunas) is { } casa)
                {
                    yield return casa;
                }
            }
        }
    }

    internal override IEnumerable<Lance> LancesPseudoLegais(Situacao situacao, Posicao origem)
    {
        foreach (Lance lance in base.LancesPseudoLegais(situacao, origem))
        {
            yield return lance;
        }

        var (pequeno, grande) = Cor == Cor.Branca
            ? (DireitosDeRoque.BrancasPequeno, DireitosDeRoque.BrancasGrande)
            : (DireitosDeRoque.PretasPequeno, DireitosDeRoque.PretasGrande);

        if (PodeRocar(situacao, pequeno, origem.Linha, vazias: [5, 6], percurso: [4, 5, 6]))
        {
            yield return new Lance(origem, new Posicao(origem.Linha, 6));
        }
        if (PodeRocar(situacao, grande, origem.Linha, vazias: [1, 2, 3], percurso: [4, 3, 2]))
        {
            yield return new Lance(origem, new Posicao(origem.Linha, 2));
        }
    }

    // O direito de roque só existe enquanto rei e torre estão nas casas iniciais.
    private bool PodeRocar(Situacao situacao, DireitosDeRoque direito, int linha, int[] vazias, int[] percurso)
    {
        Tabuleiro tabuleiro = situacao.Tabuleiro;
        return situacao.Roques.HasFlag(direito)
            && vazias.All(coluna => tabuleiro[new Posicao(linha, coluna)] == null)
            && !percurso.Any(coluna => tabuleiro.EstaAtacada(new Posicao(linha, coluna), Cor.Adversaria()));
    }
}
