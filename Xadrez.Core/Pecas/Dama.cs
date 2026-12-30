namespace Xadrez.Core.Pecas;

public sealed class Dama(Cor cor) : PecaDeslizante(cor)
{
    private static readonly (int Linhas, int Colunas)[] Todas = [.. Retas, .. Diagonais];

    public override TipoPeca Tipo => TipoPeca.Dama;
    protected override (int Linhas, int Colunas)[] Direcoes => Todas;
}
