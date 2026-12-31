import type { TipoPeca } from '../jogo/partida'
import type { Forma } from './formas'

/** Cor principal de uma superfície e a dos seus detalhes: veios, manchas ou linhas. */
export interface Superficie {
  base: string
  detalhe: string
}

export interface MaterialPeca {
  cor: string
  rugosidade: number
  metal: number
  verniz: number
  /** Luz própria da peça. */
  brilho?: { cor: string; intensidade: number }
  /** Cores da silhueta plana, usada no tabuleiro 2D e no painel. */
  plano: { cor: string; contorno: string }
}

/** Cores da interface em volta do tabuleiro; cada uma vira uma variável de estilo.css. */
export interface CoresDaInterface {
  fundo: string
  painel: string
  elevado: string
  linha: string
  texto: string
  suave: string
  destaque: string
  /** Texto sobre a cor de destaque. */
  sobreDestaque: string
}

/** Som de uma peça tocando o tabuleiro. */
export interface Timbre {
  /** Frequência principal, em hertz. */
  tom: number
  onda: OscillatorType
  /** Quanto o som demora a sumir, em segundos. */
  cauda: number
  /** Volume do estalo inicial, de 0 a 1. */
  estalo: number
}

/** Tudo o que muda de um tema para outro. A lógica do jogo não conhece nada disto. */
export interface Tema {
  id: string
  nome: string
  formas: Record<TipoPeca, Forma>
  pecas: { w: MaterialPeca; b: MaterialPeca }
  tabuleiro: {
    acabamento: 'madeira' | 'pedra' | 'painel' | 'gelo' | 'circuito'
    clara: Superficie
    escura: Superficie
    moldura: Superficie
    letras: string
  }
  cenario: { tipo: 'mesa' | 'castelo' | 'espaco' | 'gelo' | 'deserto' | 'cidade'; mesa: string }
  interface: CoresDaInterface
  marcas: { destino: string; selecao: string; ultimo: string; xeque: string }
  luz: { ambiente: number; principal: number; cor: string }
  som: Timbre
}
