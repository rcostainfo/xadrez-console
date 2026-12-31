using Xadrez.Servidor.Contas;

namespace Xadrez.Servidor.Amigos;

/// <summary>Mensagem entre amigos. Contra desconhecidos só existem as frases prontas (Partidas/Frase.cs).</summary>
public sealed class Mensagem
{
    public const int Tamanho = 500;

    public long Id { get; private set; }
    public required string AutorId { get; init; }
    public Usuario Autor { get; init; } = null!;
    public required string ParaId { get; init; }
    public Usuario Para { get; init; } = null!;
    public required string Texto { get; init; }
    public required DateTimeOffset EnviadaEm { get; init; }
    public bool Lida { get; init; }
}
