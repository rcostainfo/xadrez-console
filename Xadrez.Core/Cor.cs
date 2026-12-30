namespace Xadrez.Core;

public enum Cor
{
    Branca,
    Preta
}

public static class CorExtensions
{
    public static Cor Adversaria(this Cor cor) => cor == Cor.Branca ? Cor.Preta : Cor.Branca;
}
