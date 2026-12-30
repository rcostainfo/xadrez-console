import type { TipoPeca } from '../jogo/partida'
import type { Forma } from './formas'

export interface Madeira {
  base: string
  veio: string
}

export interface MaterialPeca {
  cor: string
  rugosidade: number
  metal: number
  verniz: number
}

/** Tudo o que muda de um tema para outro. A lógica do jogo não conhece nada disto. */
export interface Tema {
  id: string
  nome: string
  formas: Record<TipoPeca, Forma>
  pecas: { w: MaterialPeca; b: MaterialPeca }
  tabuleiro: { clara: Madeira; escura: Madeira; moldura: Madeira; letras: string }
  mesa: string
  fundo: string
  marcas: { destino: string; selecao: string; ultimo: string; xeque: string }
  luz: { ambiente: number; principal: number; cor: string }
}
