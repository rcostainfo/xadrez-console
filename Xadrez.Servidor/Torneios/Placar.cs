using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Torneios;

/// <summary>O que uma partida terminada interessa ao torneio.</summary>
public sealed record PartidaDoTorneio(string BrancasId, string PretasId, Resultado Resultado);

public sealed record Pontuacao(int Vitorias = 0, int Empates = 0, int Derrotas = 0)
{
    public int Pontos => 2 * Vitorias + Empates;
}

public static class Placar
{
    /// <summary>Em ordem de criação. A que acaba depois do fim do torneio não conta.</summary>
    public static Task<List<PartidaDoTorneio>> PartidasDoTorneioAsync(this Banco db, Torneio torneio) =>
        db.Partidas
            .Where(p => p.TorneioId == torneio.Id && p.Status == StatusDaPartida.Terminada && p.TerminadaEm <= torneio.TerminaEm)
            .OrderBy(p => p.CriadaEm)
            .Select(p => new PartidaDoTorneio(p.BrancasId!, p.PretasId!, p.Resultado))
            .ToListAsync();

    public static Dictionary<string, Pontuacao> Somar(IEnumerable<PartidaDoTorneio> partidas)
    {
        var placar = new Dictionary<string, Pontuacao>();
        void Contar(string id, Resultado vitoria, Resultado resultado)
        {
            Pontuacao p = placar.GetValueOrDefault(id) ?? new Pontuacao();
            placar[id] = resultado == Resultado.Empate ? p with { Empates = p.Empates + 1 }
                : resultado == vitoria ? p with { Vitorias = p.Vitorias + 1 }
                : p with { Derrotas = p.Derrotas + 1 };
        }
        foreach (PartidaDoTorneio partida in partidas)
        {
            Contar(partida.BrancasId, Resultado.VitoriaDasBrancas, partida.Resultado);
            Contar(partida.PretasId, Resultado.VitoriaDasPretas, partida.Resultado);
        }
        return placar;
    }
}
