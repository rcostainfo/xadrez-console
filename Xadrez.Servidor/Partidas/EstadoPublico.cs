using Xadrez.Core;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Partidas;

/// <param name="Rating">Rating no começo da partida; null se ela não for ranqueada.</param>
/// <param name="Variacao">Quanto o rating mudou; null até a partida terminar.</param>
public sealed record Jogador(string Nome, bool Conectado, int? Rating, int? Variacao);

/// <summary>
/// Retrato completo da partida, igual para todos que a acompanham. É enviado inteiro a cada mudança,
/// então quem reconecta fica em dia com uma única mensagem.
/// </summary>
public sealed record EstadoPublico(
    string Id,
    StatusDaPartida Status,
    bool Ranqueada,
    Categoria Categoria,
    string Criador,
    Jogador? Brancas,
    Jogador? Pretas,
    string? Convidado,
    int? Torneio,
    IReadOnlyList<string> Lances,
    int InicialMs,
    int IncrementoMs,
    long BrancasMs,
    long PretasMs,
    bool RelogioCorrendo,
    long? PrazoDoPrimeiroLanceMs,
    Cor? OfertaDeEmpate,
    bool PodeOferecerEmpate,
    Resultado Resultado,
    MotivoDoFim Motivo)
{
    public static EstadoPublico De(PartidaOnline p, Func<string, bool> conectado, DateTimeOffset agora)
    {
        Jogador? Descrever(Contas.Usuario? u, int? rating, int? variacao) =>
            u == null ? null : new Jogador(u.UserName!, conectado(u.Id), rating, variacao);
        bool esperandoPrimeiroLance = p.Status == StatusDaPartida.EmAndamento && !p.RelogioCorrendo;
        var lances = p.ListaDeLances;

        return new EstadoPublico(
            p.Id,
            p.Status,
            p.Ranqueada,
            p.Categoria,
            (p.CriadorId == p.BrancasId ? p.Brancas : p.Pretas)!.UserName!,
            Descrever(p.Brancas, p.RatingBrancas, p.VariacaoBrancas),
            Descrever(p.Pretas, p.RatingPretas, p.VariacaoPretas),
            p.Convidado?.UserName,
            p.TorneioId,
            lances,
            p.InicialMs,
            p.IncrementoMs,
            p.RestanteMs(Cor.Branca, agora),
            p.RestanteMs(Cor.Preta, agora),
            p.RelogioCorrendo,
            esperandoPrimeiroLance ? (long)p.ProximoPrazo(agora)!.Value.TotalMilliseconds : null,
            p.OfertaDeEmpate,
            p.RelogioCorrendo && p.OfertaDeEmpate == null
                && !(lances.Count < p.MeioLanceDaUltimaOferta + 2),
            p.Resultado,
            p.Motivo);
    }
}
