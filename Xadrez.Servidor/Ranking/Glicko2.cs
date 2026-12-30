namespace Xadrez.Servidor.Ranking;

/// <summary>
/// Força estimada de um jogador. O desvio mede a incerteza (cerca de 95% de chance de a força real
/// estar a até dois desvios do valor) e a volatilidade, o quanto o desempenho oscila.
/// </summary>
public readonly record struct Forca(double Valor, double Desvio, double Volatilidade)
{
    public static readonly Forca Inicial = new(1500, 350, 0.06);

    /// <summary>Acima disto o rating ainda é provisório e não entra na tabela de líderes.</summary>
    public const double DesvioProvisorio = 110;

    public bool Provisoria => Desvio > DesvioProvisorio;
}

/// <summary>
/// Sistema Glicko-2, de Mark Glickman (http://www.glicko.net/glicko/glicko2.pdf). Cada partida é
/// calculada assim que termina; a incerteza cresce com o tempo sem jogar.
/// </summary>
public static class Glicko2
{
    /// <summary>Quanto a volatilidade pode mudar. O autor sugere de 0,3 a 1,2.</summary>
    private const double Tau = 0.5;
    private const double Escala = 173.7178;
    private const double DesvioMinimo = 45;
    private const double DesvioMaximo = 350;

    /// <summary>Duração de um "período" do Glicko-2, a unidade em que a incerteza cresce sem jogos.</summary>
    private static readonly TimeSpan Periodo = TimeSpan.FromDays(5);

    /// <param name="pontosDeA">1 se A venceu, 0,5 no empate, 0 se perdeu.</param>
    public static (Forca A, Forca B) Jogar(Forca a, TimeSpan paradoA, Forca b, TimeSpan paradoB, double pontosDeA)
    {
        a = Envelhecer(a, paradoA);
        b = Envelhecer(b, paradoB);
        return (Limitar(Calcular(a, [(b, pontosDeA)])), Limitar(Calcular(b, [(a, 1 - pontosDeA)])));
    }

    public static Forca Envelhecer(Forca forca, TimeSpan parado)
    {
        double periodos = Math.Max(0, parado / Periodo);
        double phi = forca.Desvio / Escala;
        double novo = Math.Sqrt(phi * phi + periodos * forca.Volatilidade * forca.Volatilidade) * Escala;
        return forca with { Desvio = Math.Min(novo, DesvioMaximo) };
    }

    /// <summary>Passos 2 a 8 do artigo, exceto o aumento do desvio por período, feito em Envelhecer.</summary>
    internal static Forca Calcular(Forca jogador, IReadOnlyList<(Forca Adversario, double Pontos)> partidas)
    {
        double mu = (jogador.Valor - 1500) / Escala;
        double phi = jogador.Desvio / Escala;

        double informacao = 0;
        double diferenca = 0;
        foreach (var (adversario, pontos) in partidas)
        {
            double phiJ = adversario.Desvio / Escala;
            double g = 1 / Math.Sqrt(1 + 3 * phiJ * phiJ / (Math.PI * Math.PI));
            double esperado = 1 / (1 + Math.Exp(-g * (mu - (adversario.Valor - 1500) / Escala)));
            informacao += g * g * esperado * (1 - esperado);
            diferenca += g * (pontos - esperado);
        }

        double v = 1 / informacao;
        double delta = v * diferenca;
        double sigma = NovaVolatilidade(phi, jogador.Volatilidade, v, delta);
        double phiNovo = 1 / Math.Sqrt(1 / (phi * phi + sigma * sigma) + informacao);
        double muNovo = mu + phiNovo * phiNovo * diferenca;
        return new Forca(muNovo * Escala + 1500, phiNovo * Escala, sigma);
    }

    // Passo 5: busca por falsa posição (algoritmo de Illinois).
    private static double NovaVolatilidade(double phi, double sigma, double v, double delta)
    {
        double a = Math.Log(sigma * sigma);
        double F(double x)
        {
            double e = Math.Exp(x);
            double d = phi * phi + v + e;
            return e * (delta * delta - d) / (2 * d * d) - (x - a) / (Tau * Tau);
        }

        double inicio = a;
        double fim;
        if (delta * delta > phi * phi + v)
        {
            fim = Math.Log(delta * delta - phi * phi - v);
        }
        else
        {
            int k = 1;
            while (F(a - k * Tau) < 0)
            {
                k++;
            }
            fim = a - k * Tau;
        }

        double fInicio = F(inicio);
        double fFim = F(fim);
        for (int i = 0; i < 100 && Math.Abs(fim - inicio) > 1e-6; i++)
        {
            double meio = inicio + (inicio - fim) * fInicio / (fFim - fInicio);
            double fMeio = F(meio);
            if (fMeio * fFim <= 0)
            {
                (inicio, fInicio) = (fim, fFim);
            }
            else
            {
                fInicio /= 2;
            }
            (fim, fFim) = (meio, fMeio);
        }
        return Math.Exp(inicio / 2);
    }

    private static Forca Limitar(Forca f) => f with { Desvio = Math.Clamp(f.Desvio, DesvioMinimo, DesvioMaximo) };
}
