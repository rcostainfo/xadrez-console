using Xadrez.Core.Pecas;

namespace Xadrez.Core;

/// <summary>
/// Tudo o que define uma posição de xadrez (o mesmo conteúdo de um FEN). É imutável:
/// aplicar um lance devolve outra situação, então não é preciso desfazer lances.
/// </summary>
public sealed class Situacao
{
    private readonly Lazy<IReadOnlyList<Lance>> _lancesLegais;

    public Tabuleiro Tabuleiro { get; }
    public Cor Vez { get; }
    public DireitosDeRoque Roques { get; }

    /// <summary>Casa pela qual um peão acabou de passar em avanço duplo.</summary>
    public Posicao? EnPassant { get; }

    /// <summary>Meios-lances desde a última captura ou movimento de peão.</summary>
    public int MeiosLancesSemProgresso { get; }

    public int NumeroDoLance { get; }

    public static Situacao Inicial { get; } = Fen.Ler(Fen.Inicial);

    internal Situacao(Tabuleiro tabuleiro, Cor vez, DireitosDeRoque roques, Posicao? enPassant,
        int meiosLancesSemProgresso, int numeroDoLance)
    {
        Tabuleiro = tabuleiro;
        Vez = vez;
        Roques = roques;
        EnPassant = enPassant;
        MeiosLancesSemProgresso = meiosLancesSemProgresso;
        NumeroDoLance = numeroDoLance;
        _lancesLegais = new(GerarLancesLegais);
    }

    public IReadOnlyList<Lance> LancesLegais => _lancesLegais.Value;
    public bool EmXeque => Tabuleiro.EstaEmXeque(Vez);
    public bool Xequemate => LancesLegais.Count == 0 && EmXeque;
    public bool Afogamento => LancesLegais.Count == 0 && !EmXeque;

    public IEnumerable<Lance> LancesLegaisDe(Posicao origem) => LancesLegais.Where(l => l.Origem == origem);

    /// <summary>Peça que o lance captura, inclusive en passant, ou null.</summary>
    public Peca? PecaCapturadaPor(Lance lance) =>
        EhEnPassant(lance) ? Tabuleiro[CasaDoPeaoCapturado(lance)] : Tabuleiro[lance.Destino];

    /// <summary>Joga um lance legal e devolve a nova situação.</summary>
    public Situacao Aplicar(Lance lance)
    {
        Validar(lance);
        return AplicarSemValidar(lance);
    }

    private void Validar(Lance lance)
    {
        if (LancesLegais.Contains(lance))
        {
            return;
        }

        Peca? peca = Tabuleiro[lance.Origem];
        if (peca == null)
        {
            throw new XadrezException("Não existe peça na posição de origem escolhida!");
        }
        if (peca.Cor != Vez)
        {
            throw new XadrezException("A peça de origem escolhida não é a sua!");
        }
        if (lance.Promocao == null && LancesLegais.Any(l => l.Origem == lance.Origem && l.Destino == lance.Destino))
        {
            throw new XadrezException("Escolha a peça da promoção!");
        }
        if (peca.LancesPseudoLegais(this, lance.Origem).Contains(lance))
        {
            throw new XadrezException("Você não pode deixar seu rei em xeque!");
        }
        throw new XadrezException("Posição de destino inválida!");
    }

    private Situacao AplicarSemValidar(Lance lance)
    {
        Tabuleiro novo = Tabuleiro.Clonar();
        Peca peca = novo[lance.Origem]!;
        bool captura = PecaCapturadaPor(lance) != null;

        if (EhEnPassant(lance))
        {
            novo[CasaDoPeaoCapturado(lance)] = null;
        }
        novo[lance.Origem] = null;
        novo[lance.Destino] = lance.Promocao is { } tipo ? Peca.Criar(tipo, Vez) : peca;

        // Roque: o rei anda duas colunas e a torre passa para o outro lado dele.
        if (peca.Tipo == TipoPeca.Rei && Math.Abs(lance.Destino.Coluna - lance.Origem.Coluna) == 2)
        {
            bool pequeno = lance.Destino.Coluna == 6;
            var origemTorre = new Posicao(lance.Origem.Linha, pequeno ? 7 : 0);
            var destinoTorre = new Posicao(lance.Origem.Linha, pequeno ? 5 : 3);
            novo[destinoTorre] = novo[origemTorre];
            novo[origemTorre] = null;
        }

        bool avancoDuplo = peca.Tipo == TipoPeca.Peao && Math.Abs(lance.Destino.Linha - lance.Origem.Linha) == 2;
        Posicao? enPassant = avancoDuplo
            ? new Posicao((lance.Origem.Linha + lance.Destino.Linha) / 2, lance.Origem.Coluna)
            : null;

        return new Situacao(
            novo,
            Vez.Adversaria(),
            Roques & ~(RoquesLigadosA(lance.Origem) | RoquesLigadosA(lance.Destino)),
            enPassant,
            captura || peca.Tipo == TipoPeca.Peao ? 0 : MeiosLancesSemProgresso + 1,
            Vez == Cor.Preta ? NumeroDoLance + 1 : NumeroDoLance);
    }

    /// <summary>
    /// Identifica a posição para a regra de repetição. O en passant só conta
    /// quando a captura é realmente possível, como manda a FIDE.
    /// </summary>
    internal string ChaveDeRepeticao()
    {
        bool capturaPossivel = LancesLegais.Any(EhEnPassant);
        return $"{Fen.EscreverPecas(Tabuleiro)} {Vez} {(int)Roques} {(capturaPossivel ? EnPassant : null)}";
    }

    private List<Lance> GerarLancesLegais() =>
        Tabuleiro.Pecas()
            .Where(p => p.Peca.Cor == Vez)
            .SelectMany(p => p.Peca.LancesPseudoLegais(this, p.Posicao))
            .Where(lance => !AplicarSemValidar(lance).Tabuleiro.EstaEmXeque(Vez))
            .ToList();

    private bool EhEnPassant(Lance lance) =>
        lance.Destino == EnPassant
        && lance.Origem.Coluna != lance.Destino.Coluna
        && Tabuleiro[lance.Origem]?.Tipo == TipoPeca.Peao;

    private static Posicao CasaDoPeaoCapturado(Lance lance) => new(lance.Origem.Linha, lance.Destino.Coluna);

    // Mover ou capturar uma peça nestas casas elimina o roque correspondente.
    private static DireitosDeRoque RoquesLigadosA(Posicao casa) => (casa.Linha, casa.Coluna) switch
    {
        (7, 4) => DireitosDeRoque.BrancasPequeno | DireitosDeRoque.BrancasGrande,
        (7, 7) => DireitosDeRoque.BrancasPequeno,
        (7, 0) => DireitosDeRoque.BrancasGrande,
        (0, 4) => DireitosDeRoque.PretasPequeno | DireitosDeRoque.PretasGrande,
        (0, 7) => DireitosDeRoque.PretasPequeno,
        (0, 0) => DireitosDeRoque.PretasGrande,
        _ => DireitosDeRoque.Nenhum
    };
}
