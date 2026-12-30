import type { Casa } from '../jogo/partida'

/** Centro da casa na cena: colunas em x, fileiras em z, com as brancas do lado positivo. */
export function centroDaCasa(casa: Casa): [x: number, z: number] {
  return [casa.charCodeAt(0) - 97 - 3.5, 4.5 - Number(casa[1])]
}

export function casaNoPonto(x: number, z: number): Casa | null {
  const coluna = Math.floor(x + 4)
  const fileira = Math.floor(5 - z)
  if (coluna < 0 || coluna > 7 || fileira < 1 || fileira > 8) return null
  return `${'abcdefgh'[coluna]}${fileira}` as Casa
}
