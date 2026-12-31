using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Torneios;

public enum FaseDoTorneio
{
    Agendado,
    EmAndamento,
    Encerrado
}

/// <summary>
/// Torneio no formato arena: enquanto ele dura, quem termina uma partida já pode começar outra.
/// A classificação não é gravada; ela sai sempre das partidas (ver Placar).
/// </summary>
public sealed class Torneio
{
    public const int TamanhoDoNome = 60;

    public int Id { get; private set; }
    public required string Nome { get; init; }
    public required int Minutos { get; init; }
    public required int Incremento { get; init; }
    public required DateTimeOffset ComecaEm { get; init; }
    public required DateTimeOffset TerminaEm { get; init; }

    public Categoria Categoria => Categorias.De(TimeSpan.FromMinutes(Minutos), TimeSpan.FromSeconds(Incremento));

    public FaseDoTorneio FaseEm(DateTimeOffset agora) =>
        agora < ComecaEm ? FaseDoTorneio.Agendado
        : agora < TerminaEm ? FaseDoTorneio.EmAndamento
        : FaseDoTorneio.Encerrado;
}

public sealed class Inscricao
{
    public int TorneioId { get; init; }
    public Torneio Torneio { get; init; } = null!;
    public required string UsuarioId { get; init; }
    public Usuario Usuario { get; init; } = null!;
    public required DateTimeOffset CriadaEm { get; init; }

    /// <summary>Saiu depois de jogar: mantém os pontos, mas não recebe novas partidas.</summary>
    public bool Pausada { get; init; }
}
