import type { Cor, TipoPeca } from './partida'

export const NOME_PECA: Record<TipoPeca, string> = {
  p: 'peão',
  n: 'cavalo',
  b: 'bispo',
  r: 'torre',
  q: 'dama',
  k: 'rei',
}

const LETRA: Record<string, string> = { K: 'R', Q: 'D', R: 'T', B: 'B', N: 'C' }

/** Troca as letras das peças da notação internacional pelas usadas em português: Nf3 vira Cf3. */
export const sanEmPortugues = (san: string) => san.replace(/[KQRBN]/g, (letra) => LETRA[letra]!)

export const NOME_COR: Record<Cor, string> = { w: 'brancas', b: 'pretas' }
