using System.Text;

namespace Xadrez.Core;

public sealed record PartidaPgn(Partida Partida, IReadOnlyDictionary<string, string> Etiquetas);

/// <summary>Leitura e escrita de uma partida em PGN (Portable Game Notation).</summary>
public static class Pgn
{
    private static readonly (string Nome, string Padrao)[] Obrigatorias =
    [
        ("Event", "?"), ("Site", "?"), ("Date", "????.??.??"), ("Round", "?"), ("White", "?"), ("Black", "?")
    ];

    // Calculadas a partir da partida; valores informados por quem chama são ignorados.
    private static readonly string[] Calculadas = ["Result", "SetUp", "FEN"];

    public static string Escrever(Partida partida, IReadOnlyDictionary<string, string>? etiquetas = null)
    {
        etiquetas ??= new Dictionary<string, string>();
        var texto = new StringBuilder();
        void Etiqueta(string nome, string valor) =>
            texto.Append($"[{nome} \"{valor.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"]\n");

        foreach (var (nome, padrao) in Obrigatorias)
        {
            Etiqueta(nome, etiquetas.GetValueOrDefault(nome, padrao));
        }
        Etiqueta("Result", Simbolo(partida.Resultado));
        string fenInicial = Fen.Escrever(partida.Inicial);
        if (fenInicial != Fen.Inicial)
        {
            Etiqueta("SetUp", "1");
            Etiqueta("FEN", fenInicial);
        }
        foreach (var (nome, valor) in etiquetas)
        {
            if (!Calculadas.Contains(nome) && Obrigatorias.All(o => o.Nome != nome))
            {
                Etiqueta(nome, valor);
            }
        }

        texto.Append('\n');
        int largura = 0;
        foreach (string item in Itens(partida))
        {
            if (largura > 0 && largura + 1 + item.Length > 79)
            {
                texto.Append('\n');
                largura = 0;
            }
            else if (largura > 0)
            {
                texto.Append(' ');
                largura++;
            }
            texto.Append(item);
            largura += item.Length;
        }
        return texto.Append('\n').ToString();
    }

    /// <summary>Lê uma única partida. Comentários, variantes e avaliações são ignorados.</summary>
    public static PartidaPgn Ler(string pgn)
    {
        var etiquetas = new Dictionary<string, string>();
        Partida? partida = null;
        Resultado? resultado = null;
        int variante = 0;
        int i = 0;

        Partida Iniciar() => partida ??= etiquetas.TryGetValue("FEN", out string? fen)
            ? new Partida(Fen.Ler(fen))
            : new Partida();

        while (i < pgn.Length)
        {
            char c = pgn[i];
            if (char.IsWhiteSpace(c) || c == '\uFEFF')
            {
                i++;
            }
            else if (c == '{')
            {
                int fim = pgn.IndexOf('}', i);
                i = fim >= 0 ? fim + 1 : throw Erro("comentário sem fechamento");
            }
            else if (c == ';' || (c == '%' && (i == 0 || pgn[i - 1] == '\n')))
            {
                int fim = pgn.IndexOf('\n', i);
                i = fim >= 0 ? fim : pgn.Length;
            }
            else if (c == '(')
            {
                variante++;
                i++;
            }
            else if (c == ')')
            {
                if (--variante < 0)
                {
                    throw Erro("variante fechada sem abertura");
                }
                i++;
            }
            else if (c == '[' && variante == 0)
            {
                if (partida != null || resultado != null)
                {
                    throw Erro("o texto deve conter uma única partida");
                }
                var (nome, valor) = LerEtiqueta(pgn, ref i);
                etiquetas[nome] = valor;
            }
            else
            {
                int inicio = i++;
                while (i < pgn.Length && !char.IsWhiteSpace(pgn[i]) && !"{}()[];$".Contains(pgn[i]))
                {
                    i++;
                }
                string palavra = pgn[inicio..i];
                if (variante > 0 || palavra[0] == '$')
                {
                    continue;
                }
                if (resultado != null)
                {
                    throw Erro("há conteúdo depois do resultado");
                }
                if (LerSimbolo(palavra) is { } final)
                {
                    resultado = final;
                    continue;
                }
                string san = SemNumero(palavra);
                if (san != "")
                {
                    Partida atual = Iniciar();
                    atual.Jogar(San.Ler(atual.Atual, san));
                }
            }
        }

        if (variante > 0)
        {
            throw Erro("variante sem fechamento");
        }

        Partida lida = Iniciar();
        resultado ??= LerSimbolo(etiquetas.GetValueOrDefault("Result", "*")) ?? throw Erro("resultado inválido");
        if (resultado != Resultado.EmAndamento)
        {
            if (!lida.Terminada)
            {
                lida.EncerrarPorRegistro(resultado.Value);
            }
            else if (lida.Resultado != resultado)
            {
                throw Erro("o resultado não corresponde à posição final");
            }
        }
        return new PartidaPgn(lida, etiquetas);
    }

    private static IEnumerable<string> Itens(Partida partida)
    {
        int numero = partida.Inicial.NumeroDoLance;
        for (int i = 0; i < partida.Historico.Count; i++)
        {
            LanceJogado lance = partida.Historico[i];
            if (lance.Cor == Cor.Branca)
            {
                yield return $"{numero}.";
            }
            else if (i == 0)
            {
                yield return $"{numero}...";
            }
            yield return lance.San;
            if (lance.Cor == Cor.Preta)
            {
                numero++;
            }
        }
        yield return Simbolo(partida.Resultado);
    }

    // Lê [Nome "valor"], em que \" e \\ são escapes dentro do valor.
    private static (string Nome, string Valor) LerEtiqueta(string pgn, ref int i)
    {
        int aspas = pgn.IndexOf('"', i);
        string nome = aspas < 0 ? "" : pgn[(i + 1)..aspas].Trim();
        if (nome == "" || !nome.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            throw Erro("etiqueta malformada");
        }

        var valor = new StringBuilder();
        i = aspas + 1;
        while (i < pgn.Length && pgn[i] != '"')
        {
            if (pgn[i] == '\\' && i + 1 < pgn.Length)
            {
                i++;
            }
            valor.Append(pgn[i++]);
        }
        i++;
        while (i < pgn.Length && char.IsWhiteSpace(pgn[i]))
        {
            i++;
        }
        if (i >= pgn.Length || pgn[i] != ']')
        {
            throw Erro($"etiqueta \"{nome}\" malformada");
        }
        i++;
        return (nome, valor.ToString());
    }

    // Remove "12." ou "12..." do início, inclusive quando está colado ao lance ("1.e4").
    private static string SemNumero(string palavra)
    {
        string semDigitos = palavra.TrimStart("0123456789".ToCharArray());
        return semDigitos == "" || semDigitos[0] == '.' ? semDigitos.TrimStart('.') : palavra;
    }

    private static string Simbolo(Resultado resultado) => resultado switch
    {
        Resultado.VitoriaDasBrancas => "1-0",
        Resultado.VitoriaDasPretas => "0-1",
        Resultado.Empate => "1/2-1/2",
        _ => "*"
    };

    private static Resultado? LerSimbolo(string texto) => texto switch
    {
        "1-0" => Resultado.VitoriaDasBrancas,
        "0-1" => Resultado.VitoriaDasPretas,
        "1/2-1/2" => Resultado.Empate,
        "*" => Resultado.EmAndamento,
        _ => null
    };

    private static XadrezException Erro(string detalhe) => new($"PGN inválido: {detalhe}.");
}
