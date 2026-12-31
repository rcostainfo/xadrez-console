import { Chess, type Color, type PieceSymbol, type Square } from 'chess.js'

// Regras no navegador para a partida local. No jogo online quem decide é o servidor (Xadrez.Core),
// por isso os critérios de empate abaixo seguem os mesmos de lá.

export type Cor = Color
export type TipoPeca = PieceSymbol
export type Casa = Square
export type Promocao = 'q' | 'r' | 'b' | 'n'

export interface Lance {
  origem: Casa
  destino: Casa
  promocao?: Promocao
}

/** Tudo o que é preciso guardar para reconstruir a partida. */
export interface Registro {
  /** Posição de partida, quando não é a inicial. */
  fen?: string
  lances: Lance[]
  encerramento: { tipo: 'desistencia'; cor: Cor } | { tipo: 'reivindicado' } | null
}

export interface PecaEmJogo {
  /** Casa inicial da peça: identifica a mesma peça durante toda a partida. */
  id: Casa
  tipo: TipoPeca
  cor: Cor
  casa: Casa
  capturada: boolean
}

export interface Destino {
  casa: Casa
  captura: boolean
  promocao: boolean
}

export interface Fim {
  vencedor: Cor | null
  motivo: string
}

export interface Estado {
  vez: Cor
  pecas: PecaEmJogo[]
  destinos: ReadonlyMap<Casa, Destino[]>
  san: string[]
  ultimo: Lance | null
  reiEmXeque: Casa | null
  podeReivindicarEmpate: boolean
  fim: Fim | null
}

export type Acao =
  | { tipo: 'jogar'; lance: Lance }
  | { tipo: 'desfazer' }
  | { tipo: 'nova' }
  | { tipo: 'desistir' }
  | { tipo: 'reivindicarEmpate' }

export const REGISTRO_VAZIO: Registro = { lances: [], encerramento: null }

export const adversaria = (cor: Cor): Cor => (cor === 'w' ? 'b' : 'w')

export function reduzir(registro: Registro, acao: Acao): Registro {
  switch (acao.tipo) {
    case 'nova':
      return REGISTRO_VAZIO
    case 'desfazer':
      return registro.encerramento
        ? { ...registro, encerramento: null }
        : { ...registro, lances: registro.lances.slice(0, -1) }
  }

  const estado = calcularEstado(registro)
  if (estado.fim) return registro

  switch (acao.tipo) {
    case 'jogar': {
      const { origem, destino, promocao } = acao.lance
      const legal = estado.destinos.get(origem)?.find((d) => d.casa === destino)
      if (!legal || legal.promocao !== Boolean(promocao)) return registro
      return { ...registro, lances: [...registro.lances, acao.lance] }
    }
    case 'desistir':
      return { ...registro, encerramento: { tipo: 'desistencia', cor: estado.vez } }
    case 'reivindicarEmpate':
      return estado.podeReivindicarEmpate
        ? { ...registro, encerramento: { tipo: 'reivindicado' } }
        : registro
  }
}

/** Rei de quem perdeu, se a partida acabou com um vencedor. */
export const reiDerrotado = ({ fim, pecas }: Estado): PecaEmJogo | undefined =>
  fim?.vencedor ? pecas.find((p) => p.tipo === 'k' && p.cor !== fim.vencedor) : undefined

/** Refaz a partida a partir do registro. Lança erro se algum lance for ilegal. */
export function calcularEstado(registro: Registro): Estado {
  const jogo = new Chess(registro.fen)
  const pecas: PecaEmJogo[] = jogo
    .board()
    .flat()
    .filter((p) => p !== null)
    .map((p) => ({ id: p.square, tipo: p.type, cor: p.color, casa: p.square, capturada: false }))
  const naCasa = (casa: string) => pecas.find((p) => !p.capturada && p.casa === casa)!

  const repeticoes = new Map<string, number>()
  const registrarPosicao = () => {
    // Os quatro primeiros campos do FEN; o chess.js só informa o en passant quando a captura é possível.
    const chave = jogo.fen().split(' ', 4).join(' ')
    const vezes = (repeticoes.get(chave) ?? 0) + 1
    repeticoes.set(chave, vezes)
    return vezes
  }
  let vezesNaPosicao = registrarPosicao()

  for (const { origem, destino, promocao } of registro.lances) {
    const lance = jogo.move({ from: origem, to: destino, promotion: promocao })
    if (lance.isCapture()) naCasa(destino).capturada = true
    if (lance.isEnPassant()) naCasa(destino[0]! + origem[1]!).capturada = true

    const peca = naCasa(origem)
    peca.casa = destino
    if (lance.promotion) peca.tipo = lance.promotion
    if (lance.isKingsideCastle()) naCasa('h' + origem[1]!).casa = ('f' + origem[1]!) as Casa
    if (lance.isQueensideCastle()) naCasa('a' + origem[1]!).casa = ('d' + origem[1]!) as Casa

    vezesNaPosicao = registrarPosicao()
  }

  const vez = jogo.turn()
  const meiosLances = Number(jogo.fen().split(' ')[4])
  const fim = descobrirFim(jogo, registro, vezesNaPosicao, meiosLances)

  const destinos = new Map<Casa, Destino[]>()
  if (!fim) {
    for (const lance of jogo.moves({ verbose: true })) {
      const lista = destinos.get(lance.from) ?? []
      // As quatro promoções possíveis viram um destino só; a peça é escolhida depois.
      if (!lista.some((d) => d.casa === lance.to)) {
        lista.push({
          casa: lance.to,
          captura: lance.isCapture() || lance.isEnPassant(),
          promocao: lance.isPromotion(),
        })
      }
      destinos.set(lance.from, lista)
    }
  }

  return {
    vez,
    pecas,
    destinos,
    san: jogo.history(),
    ultimo: registro.lances.at(-1) ?? null,
    reiEmXeque: jogo.isCheck() ? pecas.find((p) => p.tipo === 'k' && p.cor === vez)!.casa : null,
    podeReivindicarEmpate: !fim && (vezesNaPosicao >= 3 || meiosLances >= 100),
    fim,
  }
}

function descobrirFim(jogo: Chess, registro: Registro, vezes: number, meiosLances: number): Fim | null {
  if (jogo.isCheckmate()) return { vencedor: adversaria(jogo.turn()), motivo: 'xeque-mate' }
  if (jogo.isStalemate()) return { vencedor: null, motivo: 'afogamento' }
  if (jogo.isInsufficientMaterial()) return { vencedor: null, motivo: 'material insuficiente' }
  if (vezes >= 5) return { vencedor: null, motivo: 'quíntupla repetição' }
  if (meiosLances >= 150) return { vencedor: null, motivo: 'regra dos 75 lances' }

  switch (registro.encerramento?.tipo) {
    case 'desistencia':
      return { vencedor: adversaria(registro.encerramento.cor), motivo: 'desistência' }
    case 'reivindicado':
      return { vencedor: null, motivo: vezes >= 3 ? 'tripla repetição' : 'regra dos 50 lances' }
    default:
      return null
  }
}
