namespace Xadrez.Core.Pecas;

public sealed class Torre(Cor cor) : PecaDeslizante(cor)
{
    public override TipoPeca Tipo => TipoPeca.Torre;
    protected override (int Linhas, int Colunas)[] Direcoes => Retas;
}
