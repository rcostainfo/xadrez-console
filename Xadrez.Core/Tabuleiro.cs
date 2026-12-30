using Xadrez.Core.Pecas;

namespace Xadrez.Core;

/// <summary>As 64 casas e suas peças. Fora desta biblioteca é somente leitura.</summary>
public sealed class Tabuleiro
{
    private readonly Peca?[] _casas;

    internal Tabuleiro() => _casas = new Peca?[64];

    private Tabuleiro(Peca?[] casas) => _casas = casas;

    public Peca? this[Posicao posicao]
    {
        get => _casas[posicao.Linha * 8 + posicao.Coluna];
        internal set => _casas[posicao.Linha * 8 + posicao.Coluna] = value;
    }

    public IEnumerable<(Posicao Posicao, Peca Peca)> Pecas()
    {
        for (int i = 0; i < _casas.Length; i++)
        {
            if (_casas[i] is { } peca)
            {
                yield return (new Posicao(i / 8, i % 8), peca);
            }
        }
    }

    public bool EstaAtacada(Posicao casa, Cor atacante) =>
        Pecas().Any(p => p.Peca.Cor == atacante && p.Peca.CasasAtacadas(this, p.Posicao).Contains(casa));

    public bool EstaEmXeque(Cor cor) => EstaAtacada(PosicaoDoRei(cor), cor.Adversaria());

    /// <summary>
    /// True quando nenhuma sequência de lances leva ao mate: só os reis, um único cavalo ou bispo,
    /// ou apenas bispos que andam em casas da mesma cor.
    /// </summary>
    public bool MaterialInsuficiente()
    {
        var pecas = Pecas().Where(p => p.Peca.Tipo != TipoPeca.Rei).ToList();
        if (pecas.Count == 0 || pecas is [{ Peca.Tipo: TipoPeca.Cavalo }])
        {
            return true;
        }
        return pecas.All(p => p.Peca.Tipo == TipoPeca.Bispo)
            && pecas.Select(p => (p.Posicao.Linha + p.Posicao.Coluna) % 2).Distinct().Count() == 1;
    }

    internal Tabuleiro Clonar() => new((Peca?[])_casas.Clone());

    private Posicao PosicaoDoRei(Cor cor) =>
        Pecas().First(p => p.Peca.Tipo == TipoPeca.Rei && p.Peca.Cor == cor).Posicao;
}
