using Xadrez.Core;

namespace Xadrez.Servidor.Torneios;

/// <param name="Desde">Quando começou a esperar.</param>
/// <param name="UltimaCor">Cor na última partida do torneio; null se ainda não jogou.</param>
public sealed record Esperando(string UsuarioId, int Pontos, double Rating, DateTimeOffset Desde,
    string? UltimoAdversario = null, Cor? UltimaCor = null);

public static class Pareamento
{
    /// <summary>Com poucos jogadores, repetir o adversário é melhor que ficar parado; mas só depois disto.</summary>
    public static readonly TimeSpan EsperaParaRepetir = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Junta quem está perto na classificação. Quem espera há mais tempo escolhe primeiro, para
    /// ninguém ficar sempre de fora quando o número é ímpar.
    /// </summary>
    public static List<(string Brancas, string Pretas)> Formar(IEnumerable<Esperando> jogadores, DateTimeOffset agora)
    {
        List<Esperando> classificados = [.. jogadores.OrderByDescending(j => j.Pontos).ThenByDescending(j => j.Rating)];
        Dictionary<Esperando, int> posicao = classificados.Select((j, i) => (j, i)).ToDictionary(x => x.j, x => x.i);
        List<Esperando> livres = [.. classificados.OrderBy(j => j.Desde)];

        var pares = new List<(string, string)>();
        while (livres.Count > 1)
        {
            Esperando a = livres[0];
            livres.RemoveAt(0);
            Esperando? b = livres.Where(b => PodemJogar(a, b, agora)).MinBy(b => Math.Abs(posicao[a] - posicao[b]));
            if (b != null)
            {
                livres.Remove(b);
                pares.Add(Cores(a, b));
            }
        }
        return pares;
    }

    private static bool PodemJogar(Esperando a, Esperando b, DateTimeOffset agora)
    {
        bool repetida = a.UltimoAdversario == b.UsuarioId || b.UltimoAdversario == a.UsuarioId;
        return !repetida || (agora - a.Desde >= EsperaParaRepetir && agora - b.Desde >= EsperaParaRepetir);
    }

    private static (string, string) Cores(Esperando a, Esperando b)
    {
        // Só decide quando as últimas cores são diferentes; senão, um dos dois repetiria de qualquer jeito.
        bool aDeBrancas = a.UltimaCor == b.UltimaCor
            ? Random.Shared.Next(2) == 0
            : a.UltimaCor == Cor.Preta || b.UltimaCor == Cor.Branca;
        return aDeBrancas ? (a.UsuarioId, b.UsuarioId) : (b.UsuarioId, a.UsuarioId);
    }
}
