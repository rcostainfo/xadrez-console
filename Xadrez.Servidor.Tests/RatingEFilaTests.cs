using Xadrez.Servidor.Fila;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Tests;

public class RatingEFilaTests
{
    private static readonly DateTimeOffset Agora = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Glicko2BateComOExemploDoArtigo()
    {
        Forca nova = Glicko2.Calcular(new Forca(1500, 200, 0.06),
        [
            (new Forca(1400, 30, 0.06), 1),
            (new Forca(1550, 100, 0.06), 0),
            (new Forca(1700, 300, 0.06), 0)
        ]);
        Assert.Equal(1464.06, nova.Valor, 0.02);
        Assert.Equal(151.52, nova.Desvio, 0.02);
        Assert.Equal(0.05999, nova.Volatilidade, 0.00001);
    }

    [Fact]
    public void ResultadoMoveOsRatingsNoSentidoCerto()
    {
        var novato = Forca.Inicial;
        var (vencedor, perdedor) = Glicko2.Jogar(novato, TimeSpan.Zero, novato, TimeSpan.Zero, 1);
        Assert.Equal(vencedor.Valor - 1500, 1500 - perdedor.Valor, 0.001);
        Assert.InRange(vencedor.Valor, 1600, 1700);
        Assert.True(vencedor.Desvio < novato.Desvio);

        var forte = new Forca(1900, 60, 0.06);
        var fraco = new Forca(1500, 60, 0.06);
        double esperado = Glicko2.Jogar(forte, TimeSpan.Zero, fraco, TimeSpan.Zero, 1).A.Valor - 1900;
        double zebra = 1900 - Glicko2.Jogar(forte, TimeSpan.Zero, fraco, TimeSpan.Zero, 0).A.Valor;
        Assert.True(zebra > 5 * esperado);
        Assert.True(Glicko2.Jogar(forte, TimeSpan.Zero, fraco, TimeSpan.Zero, 0.5).A.Valor < 1900);
    }

    [Fact]
    public void IncertezaCresceSemJogarETemLimite()
    {
        var ativo = new Forca(1700, 50, 0.06);
        Forca depois = Glicko2.Envelhecer(ativo, TimeSpan.FromDays(365));
        Assert.Equal(1700, depois.Valor);
        Assert.InRange(depois.Desvio, 80, 120);
        Assert.Equal(350, Glicko2.Envelhecer(ativo, TimeSpan.FromDays(100_000)).Desvio);
    }

    [Theory]
    [InlineData(1, 0, Categoria.Bullet)]
    [InlineData(2, 1, Categoria.Bullet)]
    [InlineData(3, 0, Categoria.Blitz)]
    [InlineData(5, 0, Categoria.Blitz)]
    [InlineData(10, 0, Categoria.Rapida)]
    [InlineData(5, 10, Categoria.Rapida)]
    public void CategoriaVemDaDuracaoEstimada(int minutos, int incremento, Categoria esperada) =>
        Assert.Equal(esperada, Categorias.De(TimeSpan.FromMinutes(minutos), TimeSpan.FromSeconds(incremento)));

    private static Candidato C(string nome, double rating, int minutos = 5, string? conexao = null) =>
        new(nome, conexao ?? nome, new Ritmo(minutos, 0), rating, Agora);

    private static string[] Pares(FilaDeEspera fila, double segundos) =>
        [.. fila.Emparelhar(Agora.AddSeconds(segundos)).Select(p => $"{p.Item1.UsuarioId}-{p.Item2.UsuarioId}")];

    [Fact]
    public void FilaPrefereORatingMaisProximoENoMesmoRitmo()
    {
        var fila = new FilaDeEspera();
        fila.Entrar(C("ana", 1500));
        fila.Entrar(C("beto", 1590));
        fila.Entrar(C("caio", 1510));
        fila.Entrar(C("dora", 1500, minutos: 3));
        Assert.Equal(["ana-caio"], Pares(fila, 0));
        Assert.Empty(Pares(fila, 0));
    }

    [Fact]
    public void FilaAceitaDiferencasMaioresComOTempo()
    {
        var fila = new FilaDeEspera();
        fila.Entrar(C("ana", 1500));
        fila.Entrar(C("beto", 2000));
        Assert.Empty(Pares(fila, 19));
        Assert.Equal(["ana-beto"], Pares(fila, 20));
    }

    [Fact]
    public void FilaNaoEmparelhaAPessoaComElaMesma()
    {
        var fila = new FilaDeEspera();
        fila.Entrar(C("ana", 1500, conexao: "1"));
        Assert.Equal("1", fila.Entrar(C("ana", 1500, conexao: "2"))!.ConexaoId);
        Assert.Empty(Pares(fila, 100));
        Assert.False(fila.Sair("1"));
        Assert.True(fila.Sair("2"));
    }
}
