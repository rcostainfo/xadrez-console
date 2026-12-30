using Xadrez.Core.Pecas;
using static Xadrez.Core.Tests.Auxiliar;

namespace Xadrez.Core.Tests;

public class RegrasTests
{
    // Os quatro primeiros testes cobrem bugs do motor original.

    [Fact]
    public void PeaoNaoSaltaPecaNoAvancoDuplo()
    {
        Partida partida = Jogar("b1c3 a7a6");
        Assert.Throws<XadrezException>(() => partida.Jogar(Lance.Ler("c2c4")));
    }

    [Fact]
    public void NaoRocaPassandoPorCasaAtacada()
    {
        Partida partida = Jogar("e2e4 b7b6 g1f3 c8a6 f1c4 a6c4 a2a3 a7a6");
        Assert.Throws<XadrezException>(() => partida.Jogar(Lance.Ler("e1g1")));
    }

    [Fact]
    public void NaoEhMateQuandoEnPassantSalvaORei()
    {
        Partida partida = Jogar("e2e4", "8/8/R7/3k4/3p4/6B1/4PN2/2R1K3 w - - 0 1");
        Assert.True(partida.Atual.EmXeque);
        Assert.False(partida.Terminada);
        Assert.Equal([Lance.Ler("d4e3")], partida.Atual.LancesLegais);
    }

    [Fact]
    public void AfogamentoTerminaEmEmpate()
    {
        Partida partida = Jogar("e2e3 a7a5 d1h5 a8a6 h5a5 h7h5 h2h4 a6h6 a5c7 f7f6 c7d7 e8f7 " +
                                "d7b7 d8d3 b7b8 d3h7 b8c8 f7g6 c8e6");
        Assert.Equal((Resultado.Empate, MotivoDoFim.Afogamento), (partida.Resultado, partida.Motivo));
    }

    [Fact]
    public void MateDoLouco()
    {
        Partida partida = Jogar("f2f3 e7e5 g2g4 d8h4");
        Assert.Equal((Resultado.VitoriaDasPretas, MotivoDoFim.Xequemate), (partida.Resultado, partida.Motivo));
        Assert.Throws<XadrezException>(() => partida.Jogar(Lance.Ler("a2a3")));
    }

    [Theory]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1g1", true)]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1c1", true)]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1", "e8c8", true)]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w kq - 0 1", "e1g1", false)]
    [InlineData("4k3/8/8/8/4r3/8/8/R3K2R w KQ - 0 1", "e1g1", false)] // em xeque
    [InlineData("4k3/8/8/8/6r1/8/8/R3K2R w KQ - 0 1", "e1g1", false)] // chega em casa atacada
    [InlineData("4k3/8/8/8/1r6/8/8/R3K2R w KQ - 0 1", "e1c1", true)]  // só a torre passa por casa atacada
    [InlineData("4k3/8/8/8/8/8/8/RN2K2R w KQ - 0 1", "e1c1", false)]  // caminho bloqueado
    public void CondicoesDoRoque(string fen, string lance, bool permitido) =>
        Assert.Equal(permitido, Permite(fen, lance));

    [Theory]
    [InlineData("e1g1", "r3k2r/8/8/8/8/8/8/R4RK1 b kq - 1 1")]
    [InlineData("e1c1", "r3k2r/8/8/8/8/8/8/2KR3R b kq - 1 1")]
    [InlineData("h1h8", "r3k2R/8/8/8/8/8/8/R3K3 b Qq - 0 1")] // captura da torre também tira o roque
    public void RoqueMoveATorreEAtualizaDireitos(string lance, string fenEsperado) =>
        Assert.Equal(fenEsperado,
            Fen.Escrever(Jogar(lance, "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1").Atual));

    [Fact]
    public void EnPassantCapturaOPeaoESoValeNoLanceSeguinte()
    {
        Partida partida = Jogar("e2e4 a7a6 e4e5 d7d5 e5d6");
        Assert.Null(partida.Atual.Tabuleiro[Posicao.Ler("d5")]);
        Assert.Equal(TipoPeca.Peao, Assert.Single(partida.PecasCapturadas(Cor.Preta)).Tipo);

        Partida tardia = Jogar("e2e4 a7a6 e4e5 d7d5 a2a3 a6a5");
        Assert.Throws<XadrezException>(() => tardia.Jogar(Lance.Ler("e5d6")));
    }

    [Theory]
    [InlineData("a7a8q", TipoPeca.Dama)]
    [InlineData("a7a8r", TipoPeca.Torre)]
    [InlineData("a7a8b", TipoPeca.Bispo)]
    [InlineData("a7a8n", TipoPeca.Cavalo)]
    public void PromoveParaAPecaEscolhida(string lance, TipoPeca esperado)
    {
        Partida partida = Jogar(lance, "8/P6k/8/8/8/8/7P/K7 w - - 0 1");
        Assert.Equal(esperado, partida.Atual.Tabuleiro[Posicao.Ler("a8")]!.Tipo);
    }

    [Fact]
    public void PromocaoExigeEscolha()
    {
        var partida = new Partida(Fen.Ler("8/P6k/8/8/8/8/8/K7 w - - 0 1"));
        var erro = Assert.Throws<XadrezException>(() => partida.Jogar(Lance.Ler("a7a8")));
        Assert.Contains("promoção", erro.Message);
    }

    [Fact]
    public void LanceIlegalNaoAlteraAPartida()
    {
        var partida = new Partida();
        Assert.Throws<XadrezException>(() => partida.Jogar(Lance.Ler("e2e5")));
        Assert.Equal(Fen.Inicial, Fen.Escrever(partida.Atual));
        Assert.Empty(partida.Historico);
    }
}
