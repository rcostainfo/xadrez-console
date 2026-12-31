namespace Xadrez.Servidor.Moderacao;

/// <summary>Quanto os lances de um lado se parecem com os do motor.</summary>
/// <param name="Lances">Quantos lances contaram: fora a abertura, os forçados e as posições já decididas.</param>
/// <param name="Perda">Soma do que cada lance perdeu em relação ao melhor, em centésimos de peão.</param>
/// <param name="Acertos">Quantos foram iguais à primeira escolha do motor.</param>
public readonly record struct Precisao(int Lances, int Perda, int Acertos);

/// <summary>Resultado da análise de uma partida ranqueada. Existe uma linha por partida analisada.</summary>
public sealed class Analise
{
    public required string PartidaId { get; init; }
    public required DateTimeOffset FeitaEm { get; init; }
    public int BrancasLances { get; init; }
    public int BrancasPerda { get; init; }
    public int BrancasAcertos { get; init; }
    public int PretasLances { get; init; }
    public int PretasPerda { get; init; }
    public int PretasAcertos { get; init; }

    public static Analise De(string partidaId, Precisao brancas, Precisao pretas, DateTimeOffset agora) => new()
    {
        PartidaId = partidaId,
        FeitaEm = agora,
        BrancasLances = brancas.Lances,
        BrancasPerda = brancas.Perda,
        BrancasAcertos = brancas.Acertos,
        PretasLances = pretas.Lances,
        PretasPerda = pretas.Perda,
        PretasAcertos = pretas.Acertos
    };
}
