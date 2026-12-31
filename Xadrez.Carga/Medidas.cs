using System.Collections.Concurrent;
using System.Diagnostics;

namespace Xadrez.Carga;

/// <summary>Tempos e erros do nível atual. Zerado quando o número de jogadores muda.</summary>
public sealed class Medidas
{
    private ConcurrentDictionary<string, ConcurrentQueue<double>> _tempos = new();
    private ConcurrentDictionary<string, int> _erros = new();

    public void Zerar() => (_tempos, _erros) = (new(), new());

    public void Tempo(string nome, long desde) =>
        _tempos.GetOrAdd(nome, _ => new()).Enqueue(Stopwatch.GetElapsedTime(desde).TotalMilliseconds);

    public void Erro(string onde, Exception e) => Erro($"{onde}: {e.GetType().Name} {e.Message.Split('\n')[0]}");

    public void Erro(string texto) => _erros.AddOrUpdate(texto, 1, (_, n) => n + 1);

    public int Erros => _erros.Values.Sum();

    /// <summary>Tempo que 95% das vezes não foi ultrapassado; 0 sem medidas.</summary>
    public double P95(string nome) => _tempos.TryGetValue(nome, out var t) ? Percentil([.. t.Order()], 0.95) : 0;

    public void Mostrar(TimeSpan duracao)
    {
        foreach (var (nome, fila) in _tempos.OrderBy(t => t.Key))
        {
            double[] t = [.. fila.Order()];
            Console.WriteLine($"    {nome,-22} {t.Length / duracao.TotalSeconds,7:F1}/s   metade {Percentil(t, 0.5),6:F0} ms   95% {Percentil(t, 0.95),6:F0} ms   99% {Percentil(t, 0.99),6:F0} ms");
        }
        foreach (var (texto, vezes) in _erros.OrderByDescending(e => e.Value).Take(8))
        {
            Console.WriteLine($"    ERRO {vezes}x {texto}");
        }
    }

    private static double Percentil(double[] t, double p) => t.Length == 0 ? 0 : t[(int)Math.Min(t.Length - 1, t.Length * p)];
}
