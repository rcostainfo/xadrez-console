import { NIVEIS } from './motor'
import { calcularEstado, REGISTRO_VAZIO, type Cor, type Registro } from './partida'

const CHAVE_PARTIDA = 'xadrez.partida'
const CHAVE_COMPUTADOR = 'xadrez.computador'

export interface ContraComputador {
  nivel: string
  /** Cor do jogador. */
  cor: Cor
  registro: Registro
}

/** Recupera a partida salva; se não houver ou estiver corrompida, começa outra. */
export function carregarPartida(): Registro {
  const registro = ler<Registro>(CHAVE_PARTIDA)
  if (!registro) return REGISTRO_VAZIO
  try {
    calcularEstado(registro)
    return registro
  } catch {
    return REGISTRO_VAZIO
  }
}

export const salvarPartida = (registro: Registro) => gravar(CHAVE_PARTIDA, registro)

/** Partida em andamento contra o computador, ou null se não houver uma válida. */
export function carregarContraComputador(): ContraComputador | null {
  const partida = ler<ContraComputador>(CHAVE_COMPUTADOR)
  try {
    if (!partida || !NIVEIS.some((n) => n.id === partida.nivel) || !['w', 'b'].includes(partida.cor)) return null
    calcularEstado(partida.registro)
    return partida
  } catch {
    return null
  }
}

export const gravarContraComputador = (partida: ContraComputador | null) => gravar(CHAVE_COMPUTADOR, partida)

export function ler<T>(chave: string): T | null {
  try {
    return JSON.parse(localStorage.getItem(chave) ?? 'null') as T | null
  } catch {
    return null
  }
}

export function gravar(chave: string, valor: unknown) {
  try {
    localStorage.setItem(chave, JSON.stringify(valor))
  } catch {
    // Sem armazenamento (modo privado, cota cheia) o jogo segue, só não é salvo.
  }
}
