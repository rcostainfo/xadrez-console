namespace Xadrez.Core;

public enum Resultado
{
    EmAndamento,
    VitoriaDasBrancas,
    VitoriaDasPretas,
    Empate
}

public enum MotivoDoFim
{
    Nenhum,
    Xequemate,
    Afogamento,
    MaterialInsuficiente,
    TriplaRepeticao,
    QuintuplaRepeticao,
    CinquentaLances,
    SetentaECincoLances,
    Desistencia,
    Acordo,
    TempoEsgotado,

    /// <summary>Resultado informado por um PGN, sem que a posição final o determine.</summary>
    Registro
}
