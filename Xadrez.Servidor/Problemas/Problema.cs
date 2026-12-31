using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Problemas;

/// <summary>Posição com uma sequência certa a encontrar, do banco aberto do Lichess.</summary>
public sealed class Problema
{
    public required string Id { get; init; }

    /// <summary>Posição antes do primeiro lance, que é do adversário.</summary>
    public required string Fen { get; init; }

    /// <summary>Lances em UCI, separados por espaço. O jogador faz o segundo, o quarto e assim por diante.</summary>
    public required string Lances { get; init; }

    /// <summary>Dificuldade, na mesma escala do rating dos jogadores. Vem pronta e não muda aqui.</summary>
    public required int Valor { get; init; }
    public required int Desvio { get; init; }

    /// <summary>Nomes dos temas usados pelo Lichess, separados por espaço.</summary>
    public required string Temas { get; init; }
}

/// <summary>Rating de um usuário nos problemas e o problema que ele tem para resolver.</summary>
public sealed class Treino
{
    /// <summary>Abaixo do começo nas partidas: a escala dos problemas do Lichess é mais dura com iniciantes.</summary>
    public static readonly Forca Inicial = Forca.Inicial with { Valor = 1200 };

    public string UsuarioId { get; private set; } = null!;
    public double Valor { get; private set; }
    public double Desvio { get; private set; }
    public double Volatilidade { get; private set; }
    public int Acertos { get; private set; }
    public int Erros { get; private set; }
    public DateTimeOffset AtualizadoEm { get; private set; }

    /// <summary>Continua o mesmo até ser respondido: recarregar a página não serve para fugir de um difícil.</summary>
    public string? ProblemaId { get; set; }
    public Problema? Problema { get; private set; }

    public Forca Forca => new(Valor, Desvio, Volatilidade);

    /// <summary>Registra a resposta ao problema atual e devolve quanto o rating mudou.</summary>
    public int Responder(Problema problema, bool acertou, DateTimeOffset agora)
    {
        var doProblema = new Forca(problema.Valor, problema.Desvio, Forca.Inicial.Volatilidade);
        var (nova, _) = Glicko2.Jogar(Forca, agora - AtualizadoEm, doProblema, TimeSpan.Zero, acertou ? 1 : 0);
        int variacao = Rating.Arredondar(nova.Valor) - Rating.Arredondar(Valor);
        (Valor, Desvio, Volatilidade) = nova;
        AtualizadoEm = agora;
        ProblemaId = null;
        if (acertou)
        {
            Acertos++;
        }
        else
        {
            Erros++;
        }
        return variacao;
    }
}

public sealed class ProblemaFeito
{
    public required string UsuarioId { get; init; }
    public required string ProblemaId { get; init; }
    public required bool Acertou { get; set; }
    public required DateTimeOffset FeitoEm { get; set; }
}
