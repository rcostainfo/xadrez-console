using System.Text.RegularExpressions;
using Xadrez.Core.Pecas;

namespace Xadrez.Core;

/// <summary>Notação algébrica padrão (SAN), como "Nf3", "exd5", "O-O" e "e8=Q#".</summary>
public static partial class San
{
    public static string Escrever(Situacao situacao, Lance lance)
    {
        Situacao depois = situacao.Aplicar(lance);
        string sufixo = depois.Xequemate ? "#" : depois.EmXeque ? "+" : "";
        return EscreverMovimento(situacao, lance) + sufixo;
    }

    public static Lance Ler(Situacao situacao, string texto)
    {
        string limpo = texto.TrimEnd('+', '#', '!', '?').Replace('0', 'O');
        if (limpo is "O-O" or "O-O-O")
        {
            int coluna = limpo == "O-O" ? 6 : 2;
            return Unico(texto, situacao.LancesLegais.Where(l =>
                situacao.Tabuleiro[l.Origem]!.Tipo == TipoPeca.Rei
                && l.Origem.Coluna == 4 && l.Destino.Coluna == coluna));
        }

        Match m = Formato().Match(limpo);
        if (!m.Success)
        {
            throw new XadrezException($"Lance inválido: \"{texto}\".");
        }

        TipoPeca tipo = m.Groups["peca"].Success ? LerTipo(m.Groups["peca"].Value) : TipoPeca.Peao;
        TipoPeca? promocao = m.Groups["promocao"].Success ? LerTipo(m.Groups["promocao"].Value) : null;
        Posicao destino = Posicao.Ler(m.Groups["destino"].Value);
        string colunaOrigem = m.Groups["coluna"].Value;
        string linhaOrigem = m.Groups["linha"].Value;

        return Unico(texto, situacao.LancesLegais.Where(l =>
            l.Destino == destino
            && l.Promocao == promocao
            && situacao.Tabuleiro[l.Origem]!.Tipo == tipo
            && l.Origem.ToString().StartsWith(colunaOrigem, StringComparison.Ordinal)
            && l.Origem.ToString().EndsWith(linhaOrigem, StringComparison.Ordinal)));
    }

    private static string EscreverMovimento(Situacao situacao, Lance lance)
    {
        TipoPeca tipo = situacao.Tabuleiro[lance.Origem]!.Tipo;
        if (tipo == TipoPeca.Rei && Math.Abs(lance.Destino.Coluna - lance.Origem.Coluna) == 2)
        {
            return lance.Destino.Coluna == 6 ? "O-O" : "O-O-O";
        }

        string captura = situacao.PecaCapturadaPor(lance) != null ? "x" : "";
        string origem = lance.Origem.ToString();
        if (tipo == TipoPeca.Peao)
        {
            string coluna = captura == "" ? "" : origem[..1];
            string promocao = lance.Promocao is { } p ? $"={p.Letra()}" : "";
            return $"{coluna}{captura}{lance.Destino}{promocao}";
        }
        return $"{tipo.Letra()}{Desambiguar(situacao, lance, tipo)}{captura}{lance.Destino}";
    }

    // Acrescenta coluna, linha ou ambas quando outra peça igual também pode ir ao destino.
    private static string Desambiguar(Situacao situacao, Lance lance, TipoPeca tipo)
    {
        var outras = situacao.LancesLegais
            .Where(l => l.Destino == lance.Destino && l.Origem != lance.Origem
                && situacao.Tabuleiro[l.Origem]!.Tipo == tipo)
            .Select(l => l.Origem)
            .ToList();
        string origem = lance.Origem.ToString();
        if (outras.Count == 0)
        {
            return "";
        }
        if (outras.All(o => o.Coluna != lance.Origem.Coluna))
        {
            return origem[..1];
        }
        return outras.All(o => o.Linha != lance.Origem.Linha) ? origem[1..] : origem;
    }

    private static Lance Unico(string texto, IEnumerable<Lance> candidatos) => candidatos.Take(2).ToList() switch
    {
        [var lance] => lance,
        [] => throw new XadrezException($"Lance ilegal: \"{texto}\"."),
        _ => throw new XadrezException($"Lance ambíguo: \"{texto}\".")
    };

    private static TipoPeca LerTipo(string letra) => (TipoPeca)"PNBRQK".IndexOf(letra[0]);

    [GeneratedRegex(@"^(?<peca>[NBRQK])?(?<coluna>[a-h])?(?<linha>[1-8])?x?(?<destino>[a-h][1-8])(=?(?<promocao>[NBRQ]))?\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex Formato();
}
