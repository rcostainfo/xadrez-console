import type { Casa, Estado, Lance, Promocao } from './partida'

// O Stockfish roda num Web Worker e conversa por texto, no protocolo UCI.

const ENDERECO = '/stockfish/stockfish-19-lite-single.js'

export interface Nivel {
  id: string
  nome: string
  /** "Skill Level" do Stockfish, de 0 a 20. */
  habilidade: number
  limite: string
  /** Chance de jogar qualquer lance legal: mesmo no mínimo, o Stockfish é forte demais para quem começa. */
  acaso: number
}

export const NIVEIS: readonly Nivel[] = [
  { id: 'iniciante', nome: 'Iniciante', habilidade: 0, limite: 'depth 1', acaso: 0.35 },
  { id: 'facil', nome: 'Fácil', habilidade: 1, limite: 'depth 2', acaso: 0.12 },
  { id: 'medio', nome: 'Médio', habilidade: 5, limite: 'depth 5', acaso: 0 },
  { id: 'dificil', nome: 'Difícil', habilidade: 12, limite: 'depth 9', acaso: 0 },
  { id: 'maximo', nome: 'Máximo', habilidade: 20, limite: 'movetime 1000', acaso: 0 },
]

export const paraUci = ({ origem, destino, promocao }: Lance) => origem + destino + (promocao ?? '')

export function deUci(texto: string): Lance {
  const lance: Lance = { origem: texto.slice(0, 2) as Casa, destino: texto.slice(2, 4) as Casa }
  return texto.length > 4 ? { ...lance, promocao: texto[4] as Promocao } : lance
}

export function lanceAoAcaso({ destinos }: Estado, sorteio = Math.random): Lance {
  const lances = [...destinos].flatMap(([origem, lista]) =>
    lista.map(({ casa, promocao }): Lance => ({ origem, destino: casa, ...(promocao && { promocao: 'q' }) })),
  )
  return lances[Math.floor(sorteio() * lances.length)]!
}

/** Avaliação de uma posição, do ponto de vista de quem tem a vez. */
export interface Avaliacao {
  /** Em centésimos de peão; não vale quando há mate. */
  pontos: number
  /** Lances até o mate; negativo se quem tem a vez é que leva. */
  mate: number | null
  /** Melhor sequência, em UCI. O primeiro é o melhor lance. */
  variante: string[]
}

const LIMITE_DA_ANALISE = 'depth 16 movetime 1500'

/** Lê uma linha "info" do motor; null se ela não traz uma avaliação completa. */
export function lerAvaliacao(linha: string): Avaliacao | null {
  const partes = /^info .*\bscore (cp|mate) (-?\d+) (?!lowerbound|upperbound).*?\bpv (.+)$/.exec(linha)
  if (!partes) return null
  const valor = Number(partes[2])
  return {
    pontos: partes[1] === 'cp' ? valor : 0,
    mate: partes[1] === 'mate' ? valor : null,
    variante: partes[3]!.trim().split(' '),
  }
}

type Canal = Pick<Worker, 'postMessage' | 'terminate' | 'onmessage' | 'onerror'>

interface Busca {
  responder: (melhor: string, avaliacao: Avaliacao | null) => void
  recusar: (erro: Error) => void
}

export class Motor {
  // O motor responde na ordem dos pedidos; uma busca abandonada continua aqui até a resposta dela chegar.
  private readonly buscas: Busca[] = []
  private avaliacao: Avaliacao | null = null
  private falha: Error | null = null
  private readonly canal: Canal

  constructor(canal: Canal = new Worker(ENDERECO)) {
    this.canal = canal
    canal.onmessage = ({ data }: MessageEvent) => {
      const linha = String(data)
      this.avaliacao = lerAvaliacao(linha) ?? this.avaliacao
      const melhor = /^bestmove ([a-h][1-8][a-h][1-8][qrbn]?)/.exec(linha)
      if (!melhor) return
      this.buscas.shift()?.responder(melhor[1]!, this.avaliacao)
      this.avaliacao = null
    }
    canal.onerror = () => {
      this.falha = new Error('Não foi possível carregar o computador.')
      for (const busca of this.buscas.splice(0)) busca.recusar(this.falha)
    }
    canal.postMessage('uci')
  }

  /** Escolhe um lance para a posição depois dos lances dados. Só o último pedido interessa a quem chama. */
  escolher(lances: Lance[], nivel: Nivel): Promise<Lance> {
    return this.buscar(lances.map(paraUci), nivel.habilidade, nivel.limite, deUci)
  }

  /** Avalia, com a força toda, a posição depois dos lances dados. Ela precisa ter algum lance legal. */
  avaliar(lances: string[]): Promise<Avaliacao> {
    return this.buscar(lances, 20, LIMITE_DA_ANALISE, (melhor, avaliacao) => {
      if (!avaliacao) throw new Error('O computador não conseguiu avaliar a posição.')
      return { ...avaliacao, variante: avaliacao.variante[0] === melhor ? avaliacao.variante : [melhor] }
    })
  }

  private buscar<T>(
    lances: string[],
    habilidade: number,
    limite: string,
    ler: (melhor: string, avaliacao: Avaliacao | null) => T,
  ): Promise<T> {
    if (this.falha) return Promise.reject(this.falha)
    return new Promise<[string, Avaliacao | null]>((responder, recusar) => {
      if (this.buscas.length > 0) this.canal.postMessage('stop')
      this.buscas.push({ responder: (melhor, avaliacao) => responder([melhor, avaliacao]), recusar })
      this.canal.postMessage(`setoption name Skill Level value ${habilidade}`)
      this.canal.postMessage(`position startpos moves ${lances.join(' ')}`)
      this.canal.postMessage(`go ${limite}`)
    }).then(([melhor, avaliacao]) => ler(melhor, avaliacao))
  }

  encerrar() {
    this.canal.terminate()
  }
}
