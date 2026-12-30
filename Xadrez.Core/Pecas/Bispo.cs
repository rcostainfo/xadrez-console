namespace Xadrez.Core.Pecas;

public sealed class Bispo(Cor cor) : PecaDeslizante(cor)
{
    public override TipoPeca Tipo => TipoPeca.Bispo;
    protected override (int Linhas, int Colunas)[] Direcoes => Diagonais;
}
