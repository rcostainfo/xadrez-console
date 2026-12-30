namespace Xadrez.Core;

/// <summary>Uma casa do tabuleiro. A linha 0 é a fileira 8 e a coluna 0 é a coluna "a".</summary>
public readonly record struct Posicao
{
    public int Linha { get; }
    public int Coluna { get; }

    public Posicao(int linha, int coluna)
    {
        if (!Existe(linha, coluna))
        {
            throw new XadrezException("Posição fora do tabuleiro!");
        }
        Linha = linha;
        Coluna = coluna;
    }

    /// <summary>Casa a <paramref name="linhas"/> e <paramref name="colunas"/> de distância, ou null se cair fora do tabuleiro.</summary>
    public Posicao? Deslocar(int linhas, int colunas) =>
        Existe(Linha + linhas, Coluna + colunas) ? new Posicao(Linha + linhas, Coluna + colunas) : null;

    /// <summary>Lê uma casa em notação de xadrez, como "e4".</summary>
    public static Posicao Ler(string texto)
    {
        if (texto is not { Length: 2 } || texto[0] is < 'a' or > 'h' || texto[1] is < '1' or > '8')
        {
            throw new XadrezException($"Casa inválida: \"{texto}\". Use o formato e4.");
        }
        return new Posicao('8' - texto[1], texto[0] - 'a');
    }

    public override string ToString() => $"{(char)('a' + Coluna)}{8 - Linha}";

    private static bool Existe(int linha, int coluna) => linha is >= 0 and < 8 && coluna is >= 0 and < 8;
}
