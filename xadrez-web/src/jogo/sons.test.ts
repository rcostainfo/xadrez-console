import { expect, it } from 'vitest'
import { calcularEstado, reiDerrotado, type Casa, type Registro } from './partida'
import { somDaMudanca } from './sons'

const estado = (lances: string, encerramento: Registro['encerramento'] = null) =>
  calcularEstado({
    lances: lances
      .split(' ')
      .filter(Boolean)
      .map((l) => ({ origem: l.slice(0, 2) as Casa, destino: l.slice(2) as Casa })),
    encerramento,
  })

it.each([
  ['lance comum', '', 'e2e4', 'lance'],
  ['captura', 'e2e4 d7d5', 'e2e4 d7d5 e4d5', 'captura'],
  ['captura com xeque', 'e2e4 e7e5 d1h5 b8c6', 'e2e4 e7e5 d1h5 b8c6 h5f7', 'xeque'],
  ['mate', 'f2f3 e7e5 g2g4', 'f2f3 e7e5 g2g4 d8h4', 'fim'],
  ['lance desfeito', 'e2e4 e7e5', 'e2e4', null],
  ['nada mudou', 'e2e4', 'e2e4', null],
  ['pulo de vários lances', '', 'e2e4 e7e5', null],
])('%s', (_, antes, depois, som) => {
  expect(somDaMudanca(estado(antes), estado(depois))).toBe(som)
})

it('desistência toca o fim e derruba o rei de quem desistiu', () => {
  const depois = estado('e2e4 e7e5', { tipo: 'desistencia', cor: 'w' })
  expect(somDaMudanca(estado('e2e4 e7e5'), depois)).toBe('fim')
  expect(reiDerrotado(depois)?.id).toBe('e1')
  expect(reiDerrotado(estado('e2e4'))).toBeUndefined()
})
