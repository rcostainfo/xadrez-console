namespace Xadrez.Core.Pecas;

/// <summary>
/// Uma peça imutável. Ela só conhece sua cor e como se move; a casa em que está
/// é informada por quem consulta, então a mesma peça pode ser compartilhada entre posições.
/// </summary>
public abstract class Peca(Cor cor)
{
    public Cor Cor { get; } = cor;
    public abstract TipoPeca Tipo { get; }

    /// <summary>Casas que a peça ataca a partir da origem, inclusive as ocupadas por peças da própria cor.</summary>
    public abstract IEnumerable<Posicao> CasasAtacadas(Tabuleiro tabuleiro, Posicao origem);

    /// <summary>Lances que respeitam o movimento da peça, sem verificar se o próprio rei fica em xeque.</summary>
    internal virtual IEnumerable<Lance> LancesPseudoLegais(Situacao situacao, Posicao origem)
    {
        foreach (Posicao destino in CasasAtacadas(situacao.Tabuleiro, origem))
        {
            if (situacao.Tabuleiro[destino]?.Cor != Cor)
            {
                yield return new Lance(origem, destino);
            }
        }
    }

    public static Peca Criar(TipoPeca tipo, Cor cor) => tipo switch
    {
        TipoPeca.Peao => new Peao(cor),
        TipoPeca.Cavalo => new Cavalo(cor),
        TipoPeca.Bispo => new Bispo(cor),
        TipoPeca.Torre => new Torre(cor),
        TipoPeca.Dama => new Dama(cor),
        TipoPeca.Rei => new Rei(cor),
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };

    /// <summary>Letra FEN: maiúscula para brancas, minúscula para pretas.</summary>
    public override string ToString() =>
        (Cor == Cor.Branca ? Tipo.Letra() : char.ToLowerInvariant(Tipo.Letra())).ToString();
}
