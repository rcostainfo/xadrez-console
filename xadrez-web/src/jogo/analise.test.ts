import { expect, it } from 'vitest'
import { chanceDeVitoria, classificar, notaDe, notaFinal, precisao, sanDaVariante, type Nota } from './analise'

const nota = (chance: number, melhor = 'a2a3'): Nota => ({ chance, texto: '', variante: [melhor] })
const MATE_DO_LOUCO = ['f2f3', 'e7e5', 'g2g4', 'd8h4']

it('a nota é sempre do ponto de vista das brancas', () => {
  const avaliacao = { pontos: 130, mate: null, variante: ['e2e4'] }
  expect(notaDe(avaliacao, 'w').texto).toBe('+1,3')
  expect(notaDe(avaliacao, 'b').texto).toBe('−1,3')
  expect(notaDe(avaliacao, 'w').chance + notaDe(avaliacao, 'b').chance).toBeCloseTo(100)
  expect(notaDe({ ...avaliacao, pontos: -3 }, 'w').texto).toBe('0,0')
})

it('mate vale vitória certa para quem o tem', () => {
  expect(notaDe({ pontos: 0, mate: 3, variante: [] }, 'b')).toMatchObject({ chance: 0, texto: '−M3' })
  expect(notaDe({ pontos: 0, mate: -2, variante: [] }, 'b')).toMatchObject({ chance: 100, texto: '+M2' })
})

it('dá a nota das posições em que a partida acabou', () => {
  expect(notaFinal(MATE_DO_LOUCO)).toMatchObject({ chance: 0, texto: '0–1' })
  expect(notaFinal(MATE_DO_LOUCO.slice(0, 3))).toBeNull()
})

it('o mesmo peão perdido pesa menos numa posição já ganha', () => {
  const igual = chanceDeVitoria(0) - chanceDeVitoria(-100)
  const ganha = chanceDeVitoria(900) - chanceDeVitoria(800)
  expect(igual).toBeGreaterThan(5 * ganha)
})

it('classifica pela chance perdida por quem jogou', () => {
  expect(classificar('h2h4', 'w', nota(50), nota(30)).classe).toBe('erroGrave')
  expect(classificar('h7h5', 'b', nota(50), nota(61)).classe).toBe('erro')
  expect(classificar('h7h5', 'b', nota(50), nota(56)).classe).toBe('imprecisao')
  // Melhorar aos olhos do motor é só ele ter enxergado mais longe.
  expect(classificar('h7h5', 'b', nota(50), nota(30))).toEqual({ classe: 'bom', perda: 0 })
  expect(classificar('a2a3', 'w', nota(50), nota(40))).toEqual({ classe: 'melhor', perda: 0 })
})

it('mede a precisão de cada lado em separado', () => {
  const lances = [0, 40, 0].map((perda) => ({ classe: 'bom' as const, perda }))
  expect(precisao(lances, 'w')).toBeCloseTo(100)
  expect(precisao(lances, 'b')).toBeLessThan(20)
  expect(precisao([], 'w')).toBeNull()
})

it('escreve a variante a partir da posição', () => {
  expect(sanDaVariante(['e2e4'], ['e7e5', 'g1f3'])).toEqual(['e5', 'Nf3'])
})
