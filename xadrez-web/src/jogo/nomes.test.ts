import { expect, it } from 'vitest'
import { sanEmPortugues } from './nomes'

it.each([
  ['Nf3', 'Cf3'],
  ['Kxe2', 'Rxe2'],
  ['Rad1', 'Tad1'],
  ['bxa8=Q#', 'bxa8=D#'],
  ['O-O-O', 'O-O-O'],
  ['exd5', 'exd5'],
])('traduz %s para %s', (san, esperado) => expect(sanEmPortugues(san)).toBe(esperado))
