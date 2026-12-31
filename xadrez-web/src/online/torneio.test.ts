import { expect, it } from 'vitest'
import { contagem, duracaoEmMinutos, podio, type Classificado } from './torneio'

it('conta o tempo que falta', () => {
  expect(contagem(-5)).toBe('00:00')
  expect(contagem(9_001)).toBe('00:10')
  expect(contagem(3_600_000 + 65_000)).toBe('1:01:05')
  expect(contagem(86_400_000 * 2 + 3_600_000 * 5)).toBe('2 d 5 h')
})

it('calcula a duração', () => {
  expect(duracaoEmMinutos({ comecaEm: '2026-12-31T20:00:00Z', terminaEm: '2026-12-31T21:30:00Z' })).toBe(90)
})

it('só põe no pódio quem pontuou', () => {
  const linha = (nome: string, pontos: number): Classificado => ({ nome, pontos, vitorias: 0, empates: 0, derrotas: 0, partida: null })
  expect(podio([linha('a', 4), linha('b', 1), linha('c', 0), linha('d', 0)]).map((c) => c.nome)).toEqual(['a', 'b'])
})
