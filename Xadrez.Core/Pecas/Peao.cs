namespace Xadrez.Core.Pecas;

public sealed class Peao(Cor cor) : Peca(cor)
{
    private static readonly TipoPeca[] Promocoes =
        [TipoPeca.Dama, TipoPeca.Torre, TipoPeca.Bispo, TipoPeca.Cavalo];

    public override TipoPeca Tipo => TipoPeca.Peao;

    private int Sentido => Cor == Cor.Branca ? -1 : 1;
    private int LinhaInicial => Cor == Cor.Branca ? 6 : 1;

    public override IEnumerable<Posicao> CasasAtacadas(Tabuleiro tabuleiro, Posicao origem)
    {
        if (origem.Deslocar(Sentido, -1) is { } esquerda)
        {
            yield return esquerda;
        }
        if (origem.Deslocar(Sentido, 1) is { } direita)
        {
            yield return direita;
        }
    }

    internal override IEnumerable<Lance> LancesPseudoLegais(Situacao situacao, Posicao origem) =>
        Destinos(situacao, origem).SelectMany(destino => destino.Linha is 0 or 7
            ? Promocoes.Select(tipo => new Lance(origem, destino, tipo))
            : [new Lance(origem, destino)]);

    private IEnumerable<Posicao> Destinos(Situacao situacao, Posicao origem)
    {
        Tabuleiro tabuleiro = situacao.Tabuleiro;

        if (origem.Deslocar(Sentido, 0) is { } frente && tabuleiro[frente] == null)
        {
            yield return frente;
            if (origem.Linha == LinhaInicial
                && frente.Deslocar(Sentido, 0) is { } dupla
                && tabuleiro[dupla] == null)
            {
                yield return dupla;
            }
        }

        foreach (Posicao casa in CasasAtacadas(tabuleiro, origem))
        {
            bool temInimigo = tabuleiro[casa] is { } alvo && alvo.Cor != Cor;
            if (temInimigo || casa == situacao.EnPassant)
            {
                yield return casa;
            }
        }
    }
}
