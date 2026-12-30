using Xadrez.Core;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Tests;

public class PartidaOnlineTests
{
    private readonly Usuario _ana = new() { UserName = "ana" };
    private readonly Usuario _beto = new() { UserName = "beto" };
    private DateTimeOffset _agora = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private PartidaOnline Iniciar(string lances = "", int minutos = 5, int incremento = 3)
    {
        var partida = PartidaOnline.Criar(_ana, Cor.Branca, TimeSpan.FromMinutes(minutos),
            TimeSpan.FromSeconds(incremento), _agora);
        partida.Entrar(_beto, _agora);
        Jogar(partida, lances);
        return partida;
    }

    private void Jogar(PartidaOnline partida, string lances)
    {
        foreach (string lance in lances.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string quem = partida.Vez == Cor.Branca ? _ana.Id : _beto.Id;
            partida.Jogar(quem, lance, partida.ListaDeLances.Count, _agora);
        }
    }

    private void Passar(double segundos) => _agora += TimeSpan.FromSeconds(segundos);

    [Fact]
    public void RelogioSoCorreDepoisDoPrimeiroLanceDeCadaUm()
    {
        PartidaOnline partida = Iniciar();
        Passar(30);
        Jogar(partida, "e2e4");
        Passar(30);
        Jogar(partida, "e7e5");
        Assert.Equal((300_000, 300_000), (partida.BrancasMs, partida.PretasMs));

        Passar(10);
        Assert.Equal(290_000, partida.RestanteMs(Cor.Branca, _agora));
        Assert.Equal(300_000, partida.RestanteMs(Cor.Preta, _agora));
        Jogar(partida, "g1f3");
        Assert.Equal(293_000, partida.BrancasMs); // 10 s gastos, 3 s de incremento
    }

    [Fact]
    public void TempoEsgotadoDaVitoriaAoAdversario()
    {
        PartidaOnline partida = Iniciar("e2e4 e7e5");
        Passar(299.9);
        Assert.False(partida.VerificarTempo(_agora));
        Passar(0.1);
        Assert.True(partida.VerificarTempo(_agora));
        Assert.Equal((Resultado.VitoriaDasPretas, MotivoDoFim.TempoEsgotado), (partida.Resultado, partida.Motivo));
        Assert.Equal((0, 300_000), (partida.BrancasMs, partida.PretasMs));
        Assert.False(partida.VerificarTempo(_agora));
    }

    [Theory]
    [InlineData("")]
    [InlineData("e2e4")]
    public void SemPrimeiroLanceNoPrazoAPartidaEhCancelada(string lances)
    {
        PartidaOnline partida = Iniciar(lances);
        Passar(120);
        Assert.True(partida.VerificarTempo(_agora));
        Assert.Equal((StatusDaPartida.Cancelada, Resultado.EmAndamento), (partida.Status, partida.Resultado));
    }

    [Fact]
    public void RetomarNaoDescontaOTempoForaDoAr()
    {
        PartidaOnline partida = Iniciar("e2e4 e7e5");
        Passar(3600);
        partida.Retomar(_agora);
        Assert.False(partida.VerificarTempo(_agora));
        Assert.Equal(300_000, partida.RestanteMs(Cor.Branca, _agora));
    }

    [Fact]
    public void MateEncerraECongelaORelogio()
    {
        PartidaOnline partida = Iniciar("f2f3 e7e5 g2g4");
        Passar(7);
        Jogar(partida, "d8h4");
        Assert.Equal((StatusDaPartida.Terminada, MotivoDoFim.Xequemate), (partida.Status, partida.Motivo));
        Passar(60);
        Assert.Equal(296_000, partida.RestanteMs(Cor.Preta, _agora));
        Assert.Equal(303_000, partida.RestanteMs(Cor.Branca, _agora));
        Assert.Null(partida.ProximoPrazo(_agora));
    }

    [Fact]
    public void RecusaLanceForaDaVezRepetidoIlegalOuDeEstranho()
    {
        PartidaOnline partida = Iniciar("e2e4");
        Assert.Throws<XadrezException>(() => partida.Jogar(_ana.Id, "d2d4", 1, _agora));
        Assert.Throws<XadrezException>(() => partida.Jogar(_beto.Id, "e7e5", 0, _agora));
        Assert.Throws<XadrezException>(() => partida.Jogar(_beto.Id, "e7e4", 1, _agora));
        Assert.Throws<XadrezException>(() => partida.Jogar("outro", "e7e5", 1, _agora));
        Assert.Equal("e2e4", partida.Lances);
    }

    [Fact]
    public void DesistirAntesDosPrimeirosLancesCancela()
    {
        PartidaOnline cedo = Iniciar("e2e4");
        cedo.Desistir(_beto.Id, _agora);
        Assert.Equal(StatusDaPartida.Cancelada, cedo.Status);

        PartidaOnline depois = Iniciar("e2e4 e7e5");
        depois.Desistir(_beto.Id, _agora);
        Assert.Equal((Resultado.VitoriaDasBrancas, MotivoDoFim.Desistencia), (depois.Resultado, depois.Motivo));
    }

    [Fact]
    public void OfertaDeEmpateAceitaRecusadaELimitada()
    {
        PartidaOnline partida = Iniciar("e2e4 e7e5");
        partida.OferecerEmpate(_ana.Id, _agora);
        Assert.Throws<XadrezException>(() => partida.ResponderEmpate(_ana.Id, true, _agora));

        Jogar(partida, "g1f3"); // a própria oferta continua valendo
        Assert.Equal(Cor.Branca, partida.OfertaDeEmpate);
        partida.ResponderEmpate(_beto.Id, false, _agora);
        Assert.Throws<XadrezException>(() => partida.OferecerEmpate(_ana.Id, _agora));

        Jogar(partida, "b8c6");
        partida.OferecerEmpate(_ana.Id, _agora);
        partida.OferecerEmpate(_beto.Id, _agora); // oferecer de volta é aceitar
        Assert.Equal((Resultado.Empate, MotivoDoFim.Acordo), (partida.Resultado, partida.Motivo));
    }

    [Fact]
    public void JogarRecusaAOfertaDoAdversario()
    {
        PartidaOnline partida = Iniciar("e2e4 e7e5");
        partida.OferecerEmpate(_beto.Id, _agora);
        Jogar(partida, "g1f3");
        Assert.Null(partida.OfertaDeEmpate);
    }

    [Fact]
    public void SoQuemTemAVezReivindicaEmpate()
    {
        PartidaOnline partida = Iniciar("g1f3 g8f6 f3g1 f6g8 g1f3 g8f6 f3g1 f6g8");
        Assert.Throws<XadrezException>(() => partida.ReivindicarEmpate(_beto.Id, _agora));
        partida.ReivindicarEmpate(_ana.Id, _agora);
        Assert.Equal(MotivoDoFim.TriplaRepeticao, partida.Motivo);
    }

    [Fact]
    public void ConviteTemDonoEValidade()
    {
        var convite = PartidaOnline.Criar(_ana, Cor.Preta, TimeSpan.FromMinutes(5), TimeSpan.Zero, _agora);
        Assert.Throws<XadrezException>(() => convite.Entrar(_ana, _agora));
        Assert.Throws<XadrezException>(() => convite.CancelarConvite(_beto.Id, _agora));

        Passar(24 * 3600);
        Assert.True(convite.VerificarTempo(_agora));
        Assert.Throws<XadrezException>(() => convite.Entrar(_beto, _agora));
    }
}
