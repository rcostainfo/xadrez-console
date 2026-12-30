using Xadrez.Core.Pecas;

namespace Xadrez.Core;

public sealed record LanceJogado(Lance Lance, string San, Cor Cor, Peca? Capturada);

/// <summary>Uma partida completa: situação atual, histórico e resultado.</summary>
public sealed class Partida
{
    private readonly List<LanceJogado> _historico = [];
    private readonly Dictionary<string, int> _repeticoes = [];

    public Situacao Inicial { get; }
    public Situacao Atual { get; private set; }
    public IReadOnlyList<LanceJogado> Historico => _historico.AsReadOnly();
    public Resultado Resultado { get; private set; }
    public MotivoDoFim Motivo { get; private set; }
    public bool Terminada => Resultado != Resultado.EmAndamento;

    public Partida() : this(Situacao.Inicial) { }

    public Partida(Situacao inicial)
    {
        Inicial = inicial;
        Atual = inicial;
        RegistrarPosicao();
    }

    /// <summary>True se o jogador da vez pode exigir empate por tripla repetição ou 50 lances.</summary>
    public bool PodeReivindicarEmpate => !Terminada && MotivoReivindicavel() != MotivoDoFim.Nenhum;

    public IEnumerable<Peca> PecasCapturadas(Cor cor) =>
        _historico.Select(l => l.Capturada).OfType<Peca>().Where(p => p.Cor == cor);

    public LanceJogado Jogar(Lance lance)
    {
        ExigirEmAndamento();
        Situacao proxima = Atual.Aplicar(lance);
        var jogado = new LanceJogado(lance, San.Escrever(Atual, lance), Atual.Vez, Atual.PecaCapturadaPor(lance));
        _historico.Add(jogado);
        Atual = proxima;
        RegistrarPosicao();
        return jogado;
    }

    public void ReivindicarEmpate()
    {
        ExigirEmAndamento();
        MotivoDoFim motivo = MotivoReivindicavel();
        if (motivo == MotivoDoFim.Nenhum)
        {
            throw new XadrezException("Ainda não há direito a reivindicar empate!");
        }
        Encerrar(Resultado.Empate, motivo);
    }

    /// <summary>Encerra por acordo. Quem chama deve garantir que os dois jogadores aceitaram.</summary>
    public void EmpatarPorAcordo()
    {
        ExigirEmAndamento();
        Encerrar(Resultado.Empate, MotivoDoFim.Acordo);
    }

    public void Desistir(Cor quemDesiste)
    {
        ExigirEmAndamento();
        Encerrar(VitoriaDe(quemDesiste.Adversaria()), MotivoDoFim.Desistencia);
    }

    /// <summary>
    /// Encerra porque o tempo de um jogador acabou. É empate se ao adversário só restou o rei.
    /// Simplificação: a FIDE também dá empate em outras posições raras em que o mate é impossível.
    /// </summary>
    public void EsgotarTempo(Cor semTempo)
    {
        ExigirEmAndamento();
        Cor adversaria = semTempo.Adversaria();
        bool soTemRei = Atual.Tabuleiro.Pecas().Count(p => p.Peca.Cor == adversaria) == 1;
        Encerrar(soTemRei ? Resultado.Empate : VitoriaDe(adversaria), MotivoDoFim.TempoEsgotado);
    }

    internal void EncerrarPorRegistro(Resultado resultado)
    {
        ExigirEmAndamento();
        Encerrar(resultado, MotivoDoFim.Registro);
    }

    private void RegistrarPosicao()
    {
        string chave = Atual.ChaveDeRepeticao();
        _repeticoes[chave] = _repeticoes.GetValueOrDefault(chave) + 1;

        // O xequemate vem primeiro: ele prevalece sobre os empates automáticos.
        if (Atual.Xequemate)
        {
            Encerrar(VitoriaDe(Atual.Vez.Adversaria()), MotivoDoFim.Xequemate);
        }
        else if (Atual.Afogamento)
        {
            Encerrar(Resultado.Empate, MotivoDoFim.Afogamento);
        }
        else if (Atual.Tabuleiro.MaterialInsuficiente())
        {
            Encerrar(Resultado.Empate, MotivoDoFim.MaterialInsuficiente);
        }
        else if (_repeticoes[chave] >= 5)
        {
            Encerrar(Resultado.Empate, MotivoDoFim.QuintuplaRepeticao);
        }
        else if (Atual.MeiosLancesSemProgresso >= 150)
        {
            Encerrar(Resultado.Empate, MotivoDoFim.SetentaECincoLances);
        }
    }

    private MotivoDoFim MotivoReivindicavel()
    {
        if (_repeticoes[Atual.ChaveDeRepeticao()] >= 3)
        {
            return MotivoDoFim.TriplaRepeticao;
        }
        return Atual.MeiosLancesSemProgresso >= 100 ? MotivoDoFim.CinquentaLances : MotivoDoFim.Nenhum;
    }

    private void Encerrar(Resultado resultado, MotivoDoFim motivo) => (Resultado, Motivo) = (resultado, motivo);

    private void ExigirEmAndamento()
    {
        if (Terminada)
        {
            throw new XadrezException("A partida já terminou!");
        }
    }

    private static Resultado VitoriaDe(Cor cor) =>
        cor == Cor.Branca ? Resultado.VitoriaDasBrancas : Resultado.VitoriaDasPretas;
}
