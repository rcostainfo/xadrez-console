using System.Globalization;
using System.Text;
using Xadrez.Core.Pecas;

namespace Xadrez.Core;

/// <summary>Leitura e escrita de posições em FEN (Forsyth-Edwards Notation).</summary>
public static class Fen
{
    public const string Inicial = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    private static readonly (char Letra, DireitosDeRoque Direito, string Rei, string Torre)[] Roques =
    [
        ('K', DireitosDeRoque.BrancasPequeno, "e1", "h1"),
        ('Q', DireitosDeRoque.BrancasGrande, "e1", "a1"),
        ('k', DireitosDeRoque.PretasPequeno, "e8", "h8"),
        ('q', DireitosDeRoque.PretasGrande, "e8", "a8")
    ];

    public static string Escrever(Situacao s)
    {
        string roques = string.Concat(Roques.Where(r => s.Roques.HasFlag(r.Direito)).Select(r => r.Letra));
        return $"{EscreverPecas(s.Tabuleiro)} {(s.Vez == Cor.Branca ? 'w' : 'b')} " +
               $"{(roques == "" ? "-" : roques)} {s.EnPassant?.ToString() ?? "-"} " +
               $"{s.MeiosLancesSemProgresso} {s.NumeroDoLance}";
    }

    public static Situacao Ler(string fen)
    {
        string[] campos = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (campos.Length != 6)
        {
            throw Erro("são esperados 6 campos");
        }

        Tabuleiro tabuleiro = LerPecas(campos[0]);
        Cor vez = campos[1] switch
        {
            "w" => Cor.Branca,
            "b" => Cor.Preta,
            _ => throw Erro("a vez deve ser w ou b")
        };
        if (tabuleiro.EstaEmXeque(vez.Adversaria()))
        {
            throw Erro("quem não tem a vez está em xeque");
        }

        return new Situacao(
            tabuleiro,
            vez,
            LerRoques(campos[2], tabuleiro),
            LerEnPassant(campos[3], tabuleiro, vez),
            LerNumero(campos[4], minimo: 0),
            LerNumero(campos[5], minimo: 1));
    }

    internal static string EscreverPecas(Tabuleiro tabuleiro)
    {
        var texto = new StringBuilder();
        for (int linha = 0; linha < 8; linha++)
        {
            if (linha > 0)
            {
                texto.Append('/');
            }
            int vazias = 0;
            for (int coluna = 0; coluna < 8; coluna++)
            {
                if (tabuleiro[new Posicao(linha, coluna)] is not { } peca)
                {
                    vazias++;
                    continue;
                }
                if (vazias > 0)
                {
                    texto.Append(vazias);
                    vazias = 0;
                }
                texto.Append(peca);
            }
            if (vazias > 0)
            {
                texto.Append(vazias);
            }
        }
        return texto.ToString();
    }

    private static Tabuleiro LerPecas(string campo)
    {
        string[] linhas = campo.Split('/');
        if (linhas.Length != 8)
        {
            throw Erro("são esperadas 8 fileiras");
        }

        var tabuleiro = new Tabuleiro();
        for (int linha = 0; linha < 8; linha++)
        {
            int coluna = 0;
            foreach (char c in linhas[linha])
            {
                if (c is >= '1' and <= '8')
                {
                    coluna += c - '0';
                    continue;
                }
                int tipo = "PNBRQK".IndexOf(char.ToUpperInvariant(c));
                if (tipo < 0 || coluna > 7)
                {
                    throw Erro($"fileira inválida \"{linhas[linha]}\"");
                }
                if (tipo == (int)TipoPeca.Peao && (linha is 0 or 7))
                {
                    throw Erro("há peão na primeira ou na última fileira");
                }
                tabuleiro[new Posicao(linha, coluna++)] =
                    Peca.Criar((TipoPeca)tipo, char.IsUpper(c) ? Cor.Branca : Cor.Preta);
            }
            if (coluna != 8)
            {
                throw Erro($"fileira inválida \"{linhas[linha]}\"");
            }
        }

        foreach (Cor cor in Enum.GetValues<Cor>())
        {
            if (tabuleiro.Pecas().Count(p => p.Peca.Tipo == TipoPeca.Rei && p.Peca.Cor == cor) != 1)
            {
                throw Erro("cada lado deve ter exatamente um rei");
            }
        }
        return tabuleiro;
    }

    private static DireitosDeRoque LerRoques(string campo, Tabuleiro tabuleiro)
    {
        var direitos = DireitosDeRoque.Nenhum;
        if (campo == "-")
        {
            return direitos;
        }
        foreach (char c in campo)
        {
            var roque = Roques.FirstOrDefault(r => r.Letra == c);
            if (roque.Rei == null || direitos.HasFlag(roque.Direito))
            {
                throw Erro($"roques inválidos \"{campo}\"");
            }
            string rei = char.IsUpper(c) ? "K" : "k";
            string torre = char.IsUpper(c) ? "R" : "r";
            if (tabuleiro[Posicao.Ler(roque.Rei)]?.ToString() != rei
                || tabuleiro[Posicao.Ler(roque.Torre)]?.ToString() != torre)
            {
                throw Erro($"o roque \"{c}\" exige rei e torre nas casas iniciais");
            }
            direitos |= roque.Direito;
        }
        return direitos;
    }

    private static Posicao? LerEnPassant(string campo, Tabuleiro tabuleiro, Cor vez)
    {
        if (campo == "-")
        {
            return null;
        }

        Posicao casa = Posicao.Ler(campo);
        int sentido = vez == Cor.Branca ? 1 : -1;
        bool valida = casa.Linha == (vez == Cor.Branca ? 2 : 5)
            && tabuleiro[casa] == null
            && tabuleiro[casa.Deslocar(-sentido, 0)!.Value] == null
            && tabuleiro[casa.Deslocar(sentido, 0)!.Value] is Peao peao
            && peao.Cor != vez;
        return valida ? casa : throw Erro($"en passant inválido \"{campo}\"");
    }

    private static int LerNumero(string campo, int minimo) =>
        int.TryParse(campo, NumberStyles.None, CultureInfo.InvariantCulture, out int valor) && valor >= minimo
            ? valor
            : throw Erro($"contador inválido \"{campo}\"");

    private static XadrezException Erro(string detalhe) => new($"FEN inválido: {detalhe}.");
}
