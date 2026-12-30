using Xadrez.Core;
using Xadrez.Core.Pecas;

namespace xadrez_console;

static class Tela
{
    public const string Ajuda =
        """
        e2        escolhe a peça e mostra os destinos
        e2e4      joga direto (roque: e1g1; promoção: e7e8q, r, b ou n)
        empate    reivindica empate por tripla repetição ou 50 lances
        desistir  abandona a partida
        fen, pgn  mostram a posição ou a partida
        sair      fecha o jogo
        """;

    public static void Limpar()
    {
        // Console.Clear falha quando a saída é redirecionada.
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }
    }

    /// <summary>Lê uma linha sem espaços nas pontas e em minúsculas, ou null se a entrada acabar.</summary>
    public static string? Perguntar(string pergunta)
    {
        Console.WriteLine();
        Console.Write(pergunta);
        return Console.ReadLine()?.Trim().ToLowerInvariant();
    }

    public static TipoPeca? PerguntarPromocao()
    {
        while (true)
        {
            switch (Perguntar("Promover para (D)ama, (T)orre, (B)ispo ou (C)avalo: "))
            {
                case null: return null;
                case "d": return TipoPeca.Dama;
                case "t": return TipoPeca.Torre;
                case "b": return TipoPeca.Bispo;
                case "c": return TipoPeca.Cavalo;
            }
        }
    }

    public static void ImprimirPartida(Partida partida)
    {
        ImprimirTabuleiro(partida.Atual.Tabuleiro);
        Console.WriteLine();
        Console.WriteLine("Peças capturadas:");
        ImprimirCapturadas("Brancas", partida.PecasCapturadas(Cor.Branca));
        ImprimirCapturadas("Pretas", partida.PecasCapturadas(Cor.Preta));
        Console.WriteLine();

        if (partida.Terminada)
        {
            Console.WriteLine($"{Descrever(partida.Resultado)} ({Descrever(partida.Motivo)})");
            return;
        }

        Console.WriteLine($"Lance: {partida.Atual.NumeroDoLance}");
        Console.WriteLine($"Aguardando jogada: {partida.Atual.Vez}");
        if (partida.Atual.EmXeque)
        {
            Console.WriteLine("XEQUE!");
        }
        if (partida.PodeReivindicarEmpate)
        {
            Console.WriteLine("Você pode reivindicar empate digitando \"empate\".");
        }
    }

    public static void ImprimirTabuleiro(Tabuleiro tabuleiro, IReadOnlySet<Posicao>? destaques = null)
    {
        for (int linha = 0; linha < 8; linha++)
        {
            Console.Write($"{8 - linha} ");
            for (int coluna = 0; coluna < 8; coluna++)
            {
                var casa = new Posicao(linha, coluna);
                if (destaques?.Contains(casa) == true)
                {
                    Console.BackgroundColor = ConsoleColor.DarkGray;
                }
                ImprimirPeca(tabuleiro[casa]);
                Console.ResetColor();
            }
            Console.WriteLine();
        }
        Console.WriteLine("  a b c d e f g h");
    }

    private static void ImprimirCapturadas(string titulo, IEnumerable<Peca> pecas)
    {
        Console.Write($"{titulo}: [ ");
        foreach (Peca peca in pecas)
        {
            ImprimirPeca(peca);
        }
        Console.WriteLine("]");
    }

    private static void ImprimirPeca(Peca? peca)
    {
        if (peca?.Cor == Cor.Preta)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
        }
        Console.Write(peca == null ? "- " : $"{Letra(peca.Tipo)} ");
        Console.ResetColor();
    }

    private static char Letra(TipoPeca tipo) => tipo switch
    {
        TipoPeca.Peao => 'P',
        TipoPeca.Cavalo => 'C',
        TipoPeca.Bispo => 'B',
        TipoPeca.Torre => 'T',
        TipoPeca.Dama => 'D',
        _ => 'R'
    };

    private static string Descrever(Resultado resultado) => resultado switch
    {
        Resultado.VitoriaDasBrancas => "Vitória das brancas",
        Resultado.VitoriaDasPretas => "Vitória das pretas",
        _ => "Empate"
    };

    private static string Descrever(MotivoDoFim motivo) => motivo switch
    {
        MotivoDoFim.Xequemate => "xeque-mate",
        MotivoDoFim.Afogamento => "afogamento",
        MotivoDoFim.MaterialInsuficiente => "material insuficiente",
        MotivoDoFim.TriplaRepeticao => "tripla repetição",
        MotivoDoFim.QuintuplaRepeticao => "quíntupla repetição",
        MotivoDoFim.CinquentaLances => "regra dos 50 lances",
        MotivoDoFim.SetentaECincoLances => "regra dos 75 lances",
        MotivoDoFim.Desistencia => "desistência",
        MotivoDoFim.Acordo => "acordo",
        MotivoDoFim.TempoEsgotado => "tempo esgotado",
        _ => "resultado registrado"
    };
}
