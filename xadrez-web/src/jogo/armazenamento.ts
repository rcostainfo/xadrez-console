import { calcularEstado, REGISTRO_VAZIO, type Registro } from './partida'

const CHAVE_PARTIDA = 'xadrez.partida'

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
