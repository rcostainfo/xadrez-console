using static Xadrez.Core.Tests.Auxiliar;

namespace Xadrez.Core.Tests;

public class NotacaoTests
{
    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("ax")]
    [InlineData("z9")]
    [InlineData("a0")]
    [InlineData("e44")]
    public void CasaInvalidaLancaErroDeXadrez(string texto) =>
        Assert.Throws<XadrezException>(() => Posicao.Ler(texto));

    [Theory]
    [InlineData("e2e4")]
    [InlineData("a7a8n")]
    public void LanceVaiEVolta(string texto) => Assert.Equal(texto, Lance.Ler(texto).ToString());

    [Theory]
    [InlineData(Fen.Inicial)]
    [InlineData("rnbqkbnr/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/RNBQKBNR w KQkq c6 0 2")]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R b Kq - 12 34")]
    public void FenVaiEVolta(string fen) => Assert.Equal(fen, Fen.Escrever(Fen.Ler(fen)));

    [Theory]
    [InlineData("")]
    [InlineData("8/8/8/8/8/8/8/8 w - - 0 1")]                    // sem reis
    [InlineData("4k3/8/8/8/8/8/8/4K2 w - - 0 1")]                // fileira incompleta
    [InlineData("4k3/8/8/8/8/8/8/4K4 w - - 0 1")]                // fileira com casas demais
    [InlineData("P3k3/8/8/8/8/8/8/4K3 w - - 0 1")]               // peão na oitava
    [InlineData("4k3/8/8/8/8/8/8/4K3 x - - 0 1")]                // vez inválida
    [InlineData("4k3/8/8/8/8/8/8/4K3 w K - 0 1")]                // roque sem torre
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - e6 0 1")]               // en passant sem peão
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - - -1 1")]               // contador negativo
    [InlineData("4k3/8/8/8/8/8/8/4K2r b - - 0 1")]               // xeque em quem não tem a vez
    public void FenInvalidoLancaErroDeXadrez(string fen) =>
        Assert.Throws<XadrezException>(() => Fen.Ler(fen));

    [Theory]
    [InlineData(Fen.Inicial, "g1f3", "Nf3")]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1c1", "O-O-O")]
    [InlineData("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1", "e4d5", "exd5")]
    [InlineData("8/P6k/8/8/8/8/8/K7 w - - 0 1", "a7a8q", "a8=Q")]
    [InlineData("7k/6pp/8/8/8/8/8/R6K w - - 0 1", "a1a8", "Ra8#")]
    [InlineData("7k/8/8/8/8/8/8/R6K w - - 0 1", "a1a8", "Ra8+")]
    [InlineData("4k3/8/8/8/8/8/K7/R6R w - - 0 1", "a1d1", "Rad1")]           // distingue pela coluna
    [InlineData("R7/4k3/8/8/8/8/7K/R7 w - - 0 1", "a1a4", "R1a4")]           // distingue pela linha
    [InlineData("1k6/8/8/8/4Q2Q/8/8/K6Q w - - 0 1", "h4e1", "Qh4e1")]          // precisa das duas
    [InlineData("4k3/4r3/8/8/8/4N3/8/N3K3 w - - 0 1", "a1c2", "Nc2")]        // a outra está cravada
    public void SanVaiEVolta(string fen, string lance, string san)
    {
        Situacao situacao = Fen.Ler(fen);
        Assert.Equal(san, San.Escrever(situacao, Lance.Ler(lance)));
        Assert.Equal(Lance.Ler(lance), San.Ler(situacao, san));
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/K7/R6R w - - 0 1", "Rd1")]  // ambíguo
    [InlineData("8/P6k/8/8/8/8/8/K7 w - - 0 1", "a8")]     // sem a promoção
    [InlineData(Fen.Inicial, "Nf6")]
    [InlineData(Fen.Inicial, "xyz")]
    public void SanInvalidoLancaErroDeXadrez(string fen, string san) =>
        Assert.Throws<XadrezException>(() => San.Ler(Fen.Ler(fen), san));

    [Fact]
    public void TodoLanceDePosicaoComplexaTemSanUnico()
    {
        Situacao s = Fen.Ler("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
        Assert.All(s.LancesLegais, lance => Assert.Equal(lance, San.Ler(s, San.Escrever(s, lance))));
    }

    [Fact]
    public void PgnVaiEVoltaComEtiquetas()
    {
        Partida partida = Jogar("f2f3 e7e5 g2g4 d8h4");
        string pgn = Pgn.Escrever(partida, new Dictionary<string, string>
        {
            ["White"] = "Ana \"A\\B\"",
            ["Result"] = "1-0" // ignorada: o resultado vem da partida
        });
        Assert.EndsWith("\n1. f3 e5 2. g4 Qh4# 0-1\n", pgn);

        PartidaPgn lida = Pgn.Ler(pgn);
        Assert.Equal("Ana \"A\\B\"", lida.Etiquetas["White"]);
        Assert.Equal("0-1", lida.Etiquetas["Result"]);
        Assert.Equal(partida.Historico.Select(l => l.San), lida.Partida.Historico.Select(l => l.San));
        Assert.Equal(MotivoDoFim.Xequemate, lida.Partida.Motivo);
    }

    [Fact]
    public void PgnComecandoPelasPretasEmPosicaoEspecial()
    {
        const string fen = "4k3/8/8/8/8/8/P7/4K3 b - - 3 12";
        string pgn = Pgn.Escrever(Jogar("e8e7 a2a4", fen));
        Assert.Contains("\n12... Ke7 13. a4 *\n", pgn);

        Partida lida = Pgn.Ler(pgn).Partida;
        Assert.Equal(fen, Fen.Escrever(lida.Inicial));
        Assert.Equal(2, lida.Historico.Count);
    }

    [Fact]
    public void PgnIgnoraComentariosVariantesEAvaliacoes()
    {
        const string pgn = """
            [Event "Teste"]
            % linha de escape
            1.e4 {bom (lance)} e5 $1 2. Nf3! (2. f4 exf4 {gambito )} (2... d5)) 2... Nc6 ; até o fim
            3. Bb5 a6 1/2-1/2
            """;
        Partida partida = Pgn.Ler(pgn).Partida;
        Assert.Equal(["e4", "e5", "Nf3", "Nc6", "Bb5", "a6"], partida.Historico.Select(l => l.San));
        Assert.Equal((Resultado.Empate, MotivoDoFim.Registro), (partida.Resultado, partida.Motivo));
    }

    [Theory]
    [InlineData("1. e4 {aberto")]
    [InlineData("1. e4 (1. d4")]
    [InlineData("1. e4 )")]
    [InlineData("[Event \"x")]
    [InlineData("1. e5 *")]
    [InlineData("1. f3 e5 2. g4 Qh4# 1-0")] // resultado contradiz o mate
    [InlineData("1. e4 * 1. d4 *")]         // duas partidas
    public void PgnInvalidoLancaErroDeXadrez(string pgn) =>
        Assert.Throws<XadrezException>(() => Pgn.Ler(pgn));
}
