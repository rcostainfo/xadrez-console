using Xadrez.Core.Pecas;

namespace Xadrez.Core;

/// <summary>Um lance em coordenadas. O roque é representado pelo movimento do rei (ex.: e1g1).</summary>
public readonly record struct Lance(Posicao Origem, Posicao Destino, TipoPeca? Promocao = null)
{
    /// <summary>Lê um lance no formato UCI, como "e2e4" ou "e7e8q".</summary>
    public static Lance Ler(string texto)
    {
        if (texto is not { Length: 4 or 5 })
        {
            throw new XadrezException($"Lance inválido: \"{texto}\". Use o formato e2e4 ou e7e8q.");
        }
        TipoPeca? promocao = null;
        if (texto.Length == 5)
        {
            promocao = texto[4] switch
            {
                'q' => TipoPeca.Dama,
                'r' => TipoPeca.Torre,
                'b' => TipoPeca.Bispo,
                'n' => TipoPeca.Cavalo,
                _ => throw new XadrezException($"Peça de promoção inválida: \"{texto[4]}\". Use q, r, b ou n.")
            };
        }
        return new Lance(Posicao.Ler(texto[..2]), Posicao.Ler(texto[2..4]), promocao);
    }

    public override string ToString() =>
        $"{Origem}{Destino}{(Promocao is { } tipo ? char.ToLowerInvariant(tipo.Letra()) : "")}";
}
