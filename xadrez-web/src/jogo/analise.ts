import { Chess } from 'chess.js'
import type { Avaliacao } from './motor'
import type { Cor } from './partida'

/** Avaliação de uma posição, pronta para mostrar e sempre do ponto de vista das brancas. */
export interface Nota {
  /** Chance de vitória das brancas, de 0 a 100. */
  chance: number
  texto: string
  /** Melhor sequência a partir da posição, em UCI; vazia se a partida acabou. */
  variante: string[]
}

export type Classe = 'melhor' | 'bom' | 'imprecisao' | 'erro' | 'erroGrave'

export interface LanceAnalisado {
  classe: Classe
  /** Quanto o lance reduziu a chance de vitória de quem jogou, de 0 a 100. */
  perda: number
}

export const CLASSES: Record<Classe, { nome: string; plural: string; simbolo: string }> = {
  melhor: { nome: 'Melhor lance', plural: 'Melhores lances', simbolo: '' },
  bom: { nome: 'Bom lance', plural: 'Bons lances', simbolo: '' },
  imprecisao: { nome: 'Imprecisão', plural: 'Imprecisões', simbolo: '?!' },
  erro: { nome: 'Erro', plural: 'Erros', simbolo: '?' },
  erroGrave: { nome: 'Erro grave', plural: 'Erros graves', simbolo: '??' },
}

export const corDoLance = (indice: number): Cor => (indice % 2 === 0 ? 'w' : 'b')

/**
 * Converte vantagem em chance de vitória. Perder um peão numa posição igual pesa muito;
 * numa já ganha, quase nada. A curva é a publicada pelo Lichess, ajustada a partidas reais.
 */
export function chanceDeVitoria(centesimos: number): number {
  const limitado = Math.max(-1000, Math.min(1000, centesimos))
  return 100 / (1 + Math.exp(-0.00368208 * limitado))
}

export function notaDe({ pontos, mate, variante }: Avaliacao, vez: Cor): Nota {
  const sinal = vez === 'w' ? 1 : -1
  if (mate !== null) {
    const ganham = mate * sinal > 0
    return { chance: ganham ? 100 : 0, texto: `${ganham ? '+' : '−'}M${Math.abs(mate)}`, variante }
  }
  const valor = pontos * sinal
  const peoes = (Math.abs(valor) / 100).toFixed(1).replace('.', ',')
  const texto = peoes === '0,0' ? peoes : `${valor > 0 ? '+' : '−'}${peoes}`
  return { chance: chanceDeVitoria(valor), texto, variante }
}

/** Refaz a partida até a posição dada. Lança erro se algum lance for ilegal. */
function posicao(lances: string[]): Chess {
  const jogo = new Chess()
  for (const lance of lances) jogo.move(lance)
  return jogo
}

/** Nota de uma posição sem lances legais, que o motor não avalia; null se ainda há o que jogar. */
export function notaFinal(lances: string[]): Nota | null {
  const jogo = posicao(lances)
  if (jogo.isCheckmate()) {
    return jogo.turn() === 'b'
      ? { chance: 100, texto: '1–0', variante: [] }
      : { chance: 0, texto: '0–1', variante: [] }
  }
  return jogo.isStalemate() ? { chance: 50, texto: '½–½', variante: [] } : null
}

export function sanDaVariante(lances: string[], variante: string[]): string[] {
  const jogo = posicao(lances)
  return variante.map((lance) => jogo.move(lance).san)
}

export function classificar(lance: string, cor: Cor, antes: Nota, depois: Nota): LanceAnalisado {
  if (lance === antes.variante[0]) return { classe: 'melhor', perda: 0 }
  const variacao = depois.chance - antes.chance
  const perda = Math.max(0, cor === 'w' ? -variacao : variacao)
  const classe = perda >= 15 ? 'erroGrave' : perda >= 10 ? 'erro' : perda >= 5 ? 'imprecisao' : 'bom'
  return { classe, perda }
}

/** Precisão de um lado, de 0 a 100; null se ele não tem lances. Também segue a curva do Lichess. */
export function precisao(analisados: LanceAnalisado[], cor: Cor): number | null {
  const notas = analisados
    .filter((_, i) => corDoLance(i) === cor)
    .map(({ perda }) => Math.max(0, Math.min(100, 103.1668 * Math.exp(-0.04354 * perda) - 3.1669)))
  return notas.length ? notas.reduce((a, b) => a + b, 0) / notas.length : null
}
