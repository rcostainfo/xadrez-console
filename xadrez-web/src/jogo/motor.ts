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

type Canal = Pick<Worker, 'postMessage' | 'terminate' | 'onmessage' | 'onerror'>

interface Busca {
  responder: (lance: Lance) => void
  recusar: (erro: Error) => void
}

export class Motor {
  // O motor responde na ordem dos pedidos; uma busca abandonada continua aqui até a resposta dela chegar.
  private readonly buscas: Busca[] = []
  private falha: Error | null = null
  private readonly canal: Canal

  constructor(canal: Canal = new Worker(ENDERECO)) {
    this.canal = canal
    canal.onmessage = ({ data }: MessageEvent) => {
      const melhor = /^bestmove ([a-h][1-8][a-h][1-8][qrbn]?)/.exec(String(data))
      if (melhor) this.buscas.shift()?.responder(deUci(melhor[1]!))
    }
    canal.onerror = () => {
      this.falha = new Error('Não foi possível carregar o computador.')
      for (const busca of this.buscas.splice(0)) busca.recusar(this.falha)
    }
    canal.postMessage('uci')
  }

  /** Escolhe um lance para a posição depois dos lances dados. Só o último pedido interessa a quem chama. */
  escolher(lances: Lance[], nivel: Nivel): Promise<Lance> {
    if (this.falha) return Promise.reject(this.falha)
    return new Promise((responder, recusar) => {
      if (this.buscas.length > 0) this.canal.postMessage('stop')
      this.buscas.push({ responder, recusar })
      this.canal.postMessage(`setoption name Skill Level value ${nivel.habilidade}`)
      this.canal.postMessage(`position startpos moves ${lances.map(paraUci).join(' ')}`)
      this.canal.postMessage(`go ${nivel.limite}`)
    })
  }

  encerrar() {
    this.canal.terminate()
  }
}
