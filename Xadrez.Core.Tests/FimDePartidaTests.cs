using static Xadrez.Core.Tests.Auxiliar;

namespace Xadrez.Core.Tests;

public class FimDePartidaTests
{
    private const string VaiEVolta = "g1f3 g8f6 f3g1 f6g8 ";

    [Fact]
    public void TriplaRepeticaoPrecisaSerReivindicada()
    {
        Partida partida = Jogar(VaiEVolta);
        Assert.False(partida.PodeReivindicarEmpate);
        Assert.Throws<XadrezException>(partida.ReivindicarEmpate);

        partida.JogarTodos(VaiEVolta);
        Assert.False(partida.Terminada);
        partida.ReivindicarEmpate();
        Assert.Equal((Resultado.Empate, MotivoDoFim.TriplaRepeticao), (partida.Resultado, partida.Motivo));
    }

    [Fact]
    public void QuintuplaRepeticaoEhAutomatica()
    {
        Partida partida = Jogar(VaiEVolta + VaiEVolta + VaiEVolta + VaiEVolta);
        Assert.Equal(MotivoDoFim.QuintuplaRepeticao, partida.Motivo);
    }

    [Theory]
    [InlineData("e2e4 ", true)]                // sem captura en passant possível: posição igual
    [InlineData("e2e4 a7a6 e4e5 d7d5 ", false)] // com captura possível: a primeira posição é diferente
    public void EnPassantSoDistingueRepeticaoQuandoEhPossivel(string abertura, bool podeReivindicar)
    {
        bool vezDasPretas = abertura == "e2e4 ";
        string ciclo = vezDasPretas ? "g8f6 g1f3 f6g8 f3g1 " : VaiEVolta;
        Assert.Equal(podeReivindicar, Jogar(abertura + ciclo + ciclo).PodeReivindicarEmpate);
    }

    [Fact]
    public void CinquentaLancesReivindicaveis()
    {
        Partida partida = Jogar("a1a2", "7k/8/8/8/8/8/8/R6K w - - 98 80");
        Assert.False(partida.PodeReivindicarEmpate);
        partida.JogarTodos("h8g8");
        partida.ReivindicarEmpate();
        Assert.Equal(MotivoDoFim.CinquentaLances, partida.Motivo);
    }

    [Fact]
    public void SetentaECincoLancesSaoAutomaticosMasOMatePrevalece()
    {
        Assert.Equal(MotivoDoFim.SetentaECincoLances,
            Jogar("a1a2", "7k/8/8/8/8/8/8/R6K w - - 149 120").Motivo);
        Assert.Equal(MotivoDoFim.Xequemate,
            Jogar("a1a8", "7k/6pp/8/8/8/8/8/R6K w - - 149 120").Motivo);
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - - 0 1", true)]
    [InlineData("4k3/8/8/8/8/8/8/4KN2 w - - 0 1", true)]
    [InlineData("4k3/8/8/8/8/8/8/4KB2 w - - 0 1", true)]
    [InlineData("2b1k3/8/8/8/8/8/8/4KB2 w - - 0 1", true)]  // bispos na mesma cor de casa
    [InlineData("4kb2/8/8/8/8/8/8/4KB2 w - - 0 1", false)]  // bispos em cores diferentes
    [InlineData("4k3/8/8/8/8/8/8/3NKN2 w - - 0 1", false)]
    [InlineData("4k3/8/8/8/8/8/P7/4K3 w - - 0 1", false)]
    public void MaterialInsuficiente(string fen, bool empate) =>
        Assert.Equal(empate, new Partida(Fen.Ler(fen)).Motivo == MotivoDoFim.MaterialInsuficiente);

    [Fact]
    public void DesistenciaEAcordo()
    {
        var desistida = new Partida();
        desistida.Desistir(Cor.Branca);
        Assert.Equal(Resultado.VitoriaDasPretas, desistida.Resultado);
        Assert.Throws<XadrezException>(() => desistida.Desistir(Cor.Preta));

        var acordada = new Partida();
        acordada.EmpatarPorAcordo();
        Assert.Equal((Resultado.Empate, MotivoDoFim.Acordo), (acordada.Resultado, acordada.Motivo));
    }

    [Theory]
    [InlineData(Cor.Preta, Resultado.VitoriaDasBrancas)]
    [InlineData(Cor.Branca, Resultado.Empate)] // às pretas só restou o rei
    public void TempoEsgotado(Cor semTempo, Resultado esperado)
    {
        var partida = new Partida(Fen.Ler("4k3/8/8/8/8/8/P7/4K3 w - - 0 1"));
        partida.EsgotarTempo(semTempo);
        Assert.Equal((esperado, MotivoDoFim.TempoEsgotado), (partida.Resultado, partida.Motivo));
    }
}
