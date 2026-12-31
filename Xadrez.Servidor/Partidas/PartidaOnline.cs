using System.Security.Cryptography;
using Xadrez.Core;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Partidas;

public enum StatusDaPartida
{
    /// <summary>Convite criado, à espera do adversário.</summary>
    Aguardando,
    EmAndamento,
    Terminada,

    /// <summary>Convite retirado, ou partida abandonada antes de os dois jogarem. Não tem resultado.</summary>
    Cancelada
}

/// <summary>
/// Uma partida entre dois usuários, com relógio. É o que fica gravado no banco. Todos os métodos
/// recebem o instante atual, e quem chama garante um acesso por vez (ver GerenciadorDePartidas).
/// </summary>
public sealed class PartidaOnline
{
    private static readonly TimeSpan PrazoNormal = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan PrazoNoTorneio = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan ValidadeDoConvite = TimeSpan.FromHours(24);

    private Partida? _motor;

    public string Id { get; private set; } = null!;
    public StatusDaPartida Status { get; private set; }
    public string CriadorId { get; private set; } = null!;
    public string? BrancasId { get; private set; }
    public string? PretasId { get; private set; }
    public Usuario? Brancas { get; private set; }
    public Usuario? Pretas { get; private set; }

    /// <summary>Num desafio, a única pessoa que pode entrar; null se o convite é para quem tiver o link.</summary>
    public string? ConvidadoId { get; private set; }
    public Usuario? Convidado { get; private set; }

    /// <summary>Lances em coordenadas separados por espaço, como "e2e4 e7e5".</summary>
    public string Lances { get; private set; } = "";

    public int InicialMs { get; private set; }
    public int IncrementoMs { get; private set; }

    /// <summary>Tempo restante no começo da vez atual, sem descontar o que está correndo.</summary>
    public long BrancasMs { get; private set; }
    public long PretasMs { get; private set; }
    public DateTimeOffset InicioDaVez { get; private set; }

    public Resultado Resultado { get; private set; }
    public MotivoDoFim Motivo { get; private set; }
    public Cor? OfertaDeEmpate { get; private set; }
    public int? MeioLanceDaUltimaOferta { get; private set; }
    public DateTimeOffset CriadaEm { get; private set; }
    public DateTimeOffset? TerminadaEm { get; private set; }

    /// <summary>Vale rating. Só as partidas da fila: entre amigos, seria fácil combinar resultados.</summary>
    public bool Ranqueada { get; private set; }

    /// <summary>Num torneio, quem não aparece ou desiste antes de jogar perde, em vez de a partida ser cancelada.</summary>
    public int? TorneioId { get; private set; }

    /// <summary>Rating de cada um no começo da partida e quanto ele mudou no fim. Nulos se não for ranqueada.</summary>
    public int? RatingBrancas { get; private set; }
    public int? RatingPretas { get; private set; }
    public int? VariacaoBrancas { get; private set; }
    public int? VariacaoPretas { get; private set; }

    private PartidaOnline() { }

    public static PartidaOnline Criar(Usuario criador, Cor cor, TimeSpan inicial, TimeSpan incremento, DateTimeOffset agora,
        Usuario? convidado = null)
    {
        var partida = new PartidaOnline
        {
            Id = RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789", 12),
            CriadorId = criador.Id,
            InicialMs = (int)inicial.TotalMilliseconds,
            IncrementoMs = (int)incremento.TotalMilliseconds,
            BrancasMs = (long)inicial.TotalMilliseconds,
            PretasMs = (long)inicial.TotalMilliseconds,
            CriadaEm = agora,
            ConvidadoId = convidado?.Id,
            Convidado = convidado
        };
        partida.Sentar(criador, cor);
        return partida;
    }

    /// <summary>Partida formada pela fila ou por um torneio: já começa com os dois jogadores.</summary>
    public static PartidaOnline CriarRanqueada((Usuario Usuario, int Rating) brancas, (Usuario Usuario, int Rating) pretas,
        TimeSpan inicial, TimeSpan incremento, DateTimeOffset agora, int? torneioId = null)
    {
        PartidaOnline partida = Criar(brancas.Usuario, Cor.Branca, inicial, incremento, agora);
        partida.Entrar(pretas.Usuario, agora);
        partida.Ranqueada = true;
        partida.TorneioId = torneioId;
        partida.RatingBrancas = brancas.Rating;
        partida.RatingPretas = pretas.Rating;
        return partida;
    }

    public Categoria Categoria =>
        Categorias.De(TimeSpan.FromMilliseconds(InicialMs), TimeSpan.FromMilliseconds(IncrementoMs));

    /// <summary>Sem um lance de cada lado não houve jogo: vale ponto no torneio, mas não rating.</summary>
    public bool FaltaAplicarRating => Ranqueada && Status == StatusDaPartida.Terminada && VariacaoBrancas == null
        && ListaDeLances.Count >= 2;

    public void RegistrarRating((int Brancas, int Pretas) antes, (int Brancas, int Pretas) variacao)
    {
        (RatingBrancas, RatingPretas) = antes;
        (VariacaoBrancas, VariacaoPretas) = variacao;
    }

    public IReadOnlyList<string> ListaDeLances => Lances.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    public Cor Vez => Motor.Atual.Vez;

    /// <summary>O relógio só anda depois que cada lado fez um lance; antes vale o prazo do primeiro lance.</summary>
    public bool RelogioCorrendo => Status == StatusDaPartida.EmAndamento && Motor.Historico.Count >= 2;

    private Partida Motor => _motor ??= RefazerMotor();

    public Cor? CorDe(string usuarioId) =>
        usuarioId == BrancasId ? Cor.Branca : usuarioId == PretasId ? Cor.Preta : null;

    public long RestanteMs(Cor cor, DateTimeOffset agora)
    {
        long restante = cor == Cor.Branca ? BrancasMs : PretasMs;
        return RelogioCorrendo && cor == Vez ? Math.Max(0, restante - DecorridoMs(agora)) : restante;
    }

    /// <summary>Quanto falta para a partida mudar sozinha (tempo ou prazo esgotado), ou null se nada está correndo.</summary>
    public TimeSpan? ProximoPrazo(DateTimeOffset agora)
    {
        if (Status != StatusDaPartida.EmAndamento)
        {
            return null;
        }
        long ms = RelogioCorrendo
            ? RestanteMs(Vez, agora)
            : (long)(TorneioId == null ? PrazoNormal : PrazoNoTorneio).TotalMilliseconds - DecorridoMs(agora);
        return TimeSpan.FromMilliseconds(Math.Max(0, ms));
    }

    /// <summary>Encerra a partida se o tempo já acabou. Devolve true se algo mudou.</summary>
    public bool VerificarTempo(DateTimeOffset agora)
    {
        if (Status == StatusDaPartida.Aguardando && agora - CriadaEm >= ValidadeDoConvite)
        {
            Cancelar(agora);
            return true;
        }
        if (ProximoPrazo(agora) != TimeSpan.Zero)
        {
            return false;
        }
        if (!RelogioCorrendo && TorneioId == null)
        {
            Cancelar(agora);
            return true;
        }

        if (Vez == Cor.Branca)
        {
            BrancasMs = 0;
        }
        else
        {
            PretasMs = 0;
        }
        Motor.EsgotarTempo(Vez);
        CopiarFim(agora);
        return true;
    }

    /// <summary>Recomeça a contar a vez atual, para ninguém perder tempo enquanto o servidor esteve fora do ar.</summary>
    public void Retomar(DateTimeOffset agora) => InicioDaVez = agora;

    public void Entrar(Usuario usuario, DateTimeOffset agora)
    {
        if (CorDe(usuario.Id) != null)
        {
            throw new XadrezException("Você já está nesta partida.");
        }
        if (Status != StatusDaPartida.Aguardando)
        {
            throw new XadrezException("Este convite não está mais disponível.");
        }
        if (ConvidadoId != null && ConvidadoId != usuario.Id)
        {
            throw new XadrezException("Este desafio é para outra pessoa.");
        }
        Sentar(usuario, BrancasId == null ? Cor.Branca : Cor.Preta);
        Status = StatusDaPartida.EmAndamento;
        InicioDaVez = agora;
    }

    /// <summary>Vale para quem convidou e para quem recusa um desafio.</summary>
    public void CancelarConvite(string usuarioId, DateTimeOffset agora)
    {
        if (Status != StatusDaPartida.Aguardando || (usuarioId != CriadorId && usuarioId != ConvidadoId))
        {
            throw new XadrezException("Este convite não pode ser cancelado.");
        }
        Cancelar(agora);
    }

    /// <param name="meioLance">Quantos lances o jogador via no tabuleiro; evita aplicar um lance repetido ou atrasado.</param>
    public void Jogar(string usuarioId, string texto, int meioLance, DateTimeOffset agora)
    {
        Cor cor = ExigirJogador(usuarioId);
        if (meioLance != Motor.Historico.Count)
        {
            throw new XadrezException("O tabuleiro mudou antes de o seu lance chegar.");
        }
        if (cor != Vez)
        {
            throw new XadrezException("Não é a sua vez.");
        }

        Lance lance = Lance.Ler(texto);
        bool contaTempo = RelogioCorrendo;
        long restante = RestanteMs(cor, agora);
        Motor.Jogar(lance);

        Lances = Lances == "" ? lance.ToString() : $"{Lances} {lance}";
        if (contaTempo)
        {
            restante += IncrementoMs;
            if (cor == Cor.Branca)
            {
                BrancasMs = restante;
            }
            else
            {
                PretasMs = restante;
            }
        }
        InicioDaVez = agora;
        // Jogar em vez de responder recusa a oferta do adversário; a própria oferta continua de pé.
        if (OfertaDeEmpate == cor.Adversaria())
        {
            OfertaDeEmpate = null;
        }
        if (Motor.Terminada)
        {
            CopiarFim(agora);
        }
    }

    public void Desistir(string usuarioId, DateTimeOffset agora)
    {
        Cor cor = ExigirJogador(usuarioId);
        if (!RelogioCorrendo && TorneioId == null)
        {
            Cancelar(agora);
            return;
        }
        Motor.Desistir(cor);
        CopiarFim(agora);
    }

    public void OferecerEmpate(string usuarioId, DateTimeOffset agora)
    {
        Cor cor = ExigirJogador(usuarioId);
        if (OfertaDeEmpate == cor.Adversaria())
        {
            ResponderEmpate(usuarioId, aceita: true, agora);
            return;
        }
        int meioLance = Motor.Historico.Count;
        if (!RelogioCorrendo || OfertaDeEmpate != null || meioLance < MeioLanceDaUltimaOferta + 2)
        {
            throw new XadrezException("Você não pode oferecer empate agora.");
        }
        OfertaDeEmpate = cor;
        MeioLanceDaUltimaOferta = meioLance;
    }

    public void ResponderEmpate(string usuarioId, bool aceita, DateTimeOffset agora)
    {
        Cor cor = ExigirJogador(usuarioId);
        if (OfertaDeEmpate != cor.Adversaria())
        {
            throw new XadrezException("Não há oferta de empate para responder.");
        }
        OfertaDeEmpate = null;
        if (aceita)
        {
            Motor.EmpatarPorAcordo();
            CopiarFim(agora);
        }
    }

    public void ReivindicarEmpate(string usuarioId, DateTimeOffset agora)
    {
        if (ExigirJogador(usuarioId) != Vez)
        {
            throw new XadrezException("Só quem tem a vez pode reivindicar empate.");
        }
        Motor.ReivindicarEmpate();
        CopiarFim(agora);
    }

    private Cor ExigirJogador(string usuarioId)
    {
        Cor cor = CorDe(usuarioId) ?? throw new XadrezException("Você não joga esta partida.");
        return Status == StatusDaPartida.EmAndamento
            ? cor
            : throw new XadrezException("A partida não está em andamento.");
    }

    private void Sentar(Usuario usuario, Cor cor)
    {
        if (cor == Cor.Branca)
        {
            (Brancas, BrancasId) = (usuario, usuario.Id);
        }
        else
        {
            (Pretas, PretasId) = (usuario, usuario.Id);
        }
    }

    private void CopiarFim(DateTimeOffset agora)
    {
        // Congela o relógio de quem estava pensando antes de a partida sair de andamento.
        long brancas = RestanteMs(Cor.Branca, agora);
        long pretas = RestanteMs(Cor.Preta, agora);
        (BrancasMs, PretasMs) = (brancas, pretas);
        Status = StatusDaPartida.Terminada;
        Resultado = Motor.Resultado;
        Motivo = Motor.Motivo;
        OfertaDeEmpate = null;
        TerminadaEm = agora;
    }

    private void Cancelar(DateTimeOffset agora)
    {
        Status = StatusDaPartida.Cancelada;
        OfertaDeEmpate = null;
        TerminadaEm = agora;
    }

    private long DecorridoMs(DateTimeOffset agora) => Math.Max(0, (long)(agora - InicioDaVez).TotalMilliseconds);

    private Partida RefazerMotor()
    {
        var motor = new Partida();
        foreach (string lance in ListaDeLances)
        {
            motor.Jogar(Lance.Ler(lance));
        }
        return motor;
    }
}
