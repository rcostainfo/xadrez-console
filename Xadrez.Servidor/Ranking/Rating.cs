using Xadrez.Core;
using Xadrez.Servidor.Contas;

namespace Xadrez.Servidor.Ranking;

public enum Categoria
{
    Bullet,
    Blitz,
    Rapida
}

public static class Categorias
{
    /// <summary>Classifica pela duração estimada de cada lado, supondo 40 lances.</summary>
    public static Categoria De(TimeSpan inicial, TimeSpan incremento) =>
        (inicial + 40 * incremento).TotalMinutes switch
        {
            < 3 => Categoria.Bullet,
            < 10 => Categoria.Blitz,
            _ => Categoria.Rapida
        };
}

/// <summary>Rating de um usuário em uma categoria. Só existe depois da primeira partida ranqueada.</summary>
public sealed class Rating
{
    public string UsuarioId { get; private set; } = null!;
    public Categoria Categoria { get; private set; }
    public Usuario Usuario { get; private set; } = null!;

    public double Valor { get; private set; }
    public double Desvio { get; private set; }
    public double Volatilidade { get; private set; }
    public int Vitorias { get; private set; }
    public int Empates { get; private set; }
    public int Derrotas { get; private set; }
    public DateTimeOffset AtualizadoEm { get; private set; }

    public Forca Forca => new(Valor, Desvio, Volatilidade);

    /// <summary>Atualiza os dois lados pelo resultado e devolve a variação de cada um, já arredondada.</summary>
    public static (int Brancas, int Pretas) Aplicar(Rating brancas, Rating pretas, Resultado resultado, DateTimeOffset agora)
    {
        double pontos = resultado switch
        {
            Resultado.VitoriaDasBrancas => 1,
            Resultado.VitoriaDasPretas => 0,
            Resultado.Empate => 0.5,
            _ => throw new ArgumentOutOfRangeException(nameof(resultado))
        };
        var (novaBrancas, novaPretas) = Glicko2.Jogar(
            brancas.Forca, agora - brancas.AtualizadoEm, pretas.Forca, agora - pretas.AtualizadoEm, pontos);
        return (brancas.Registrar(novaBrancas, pontos, agora), pretas.Registrar(novaPretas, 1 - pontos, agora));
    }

    private int Registrar(Forca nova, double pontos, DateTimeOffset agora)
    {
        int variacao = Arredondar(nova.Valor) - Arredondar(Valor);
        (Valor, Desvio, Volatilidade) = nova;
        AtualizadoEm = agora;
        switch (pontos)
        {
            case 1: Vitorias++; break;
            case 0: Derrotas++; break;
            default: Empates++; break;
        }
        return variacao;
    }

    public static int Arredondar(double valor) => (int)Math.Round(valor);
}
