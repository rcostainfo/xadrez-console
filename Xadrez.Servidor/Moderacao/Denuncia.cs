using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Moderacao;

public enum MotivoDaDenuncia
{
    /// <summary>Uso de programa ou ajuda de outra pessoa.</summary>
    Trapaca,

    /// <summary>Combinou o resultado ou perdeu de propósito.</summary>
    ResultadoCombinado,
    NomeOfensivo,

    /// <summary>Mensagem ofensiva numa conversa.</summary>
    Ofensa,
    Outro
}

/// <summary>Separadas, para o texto de uma mensagem não se passar por fala de outra pessoa.</summary>
public sealed record FalaDenunciada(string De, string Texto);

public sealed class Denuncia
{
    public const int TamanhoDoDetalhe = 500;

    public int Id { get; init; }
    /// <summary>null se a denúncia é de uma conversa.</summary>
    public string? PartidaId { get; init; }
    public PartidaOnline? Partida { get; init; }

    /// <summary>Fim da conversa denunciada: a moderação não tem acesso ao resto.</summary>
    public IReadOnlyList<FalaDenunciada>? Trecho { get; init; }
    public required string AutorId { get; init; }
    public Usuario Autor { get; init; } = null!;
    public required string AcusadoId { get; init; }
    public Usuario Acusado { get; init; } = null!;
    public required MotivoDaDenuncia Motivo { get; init; }
    public string? Detalhe { get; init; }
    public required DateTimeOffset CriadaEm { get; init; }
    public DateTimeOffset? ResolvidaEm { get; init; }
}
