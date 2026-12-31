import { expect, it } from 'vitest'
import { calcularEstado } from './partida'
import { deUci } from './motor'
import { corDeQuemResolve, julgar, solucaoEmSan, temasEmPortugues, type Problema } from './problema'

// O rei preto anda e as brancas dão mate na última fileira, com a torre a ou a b.
const DOIS_MATES: Problema = {
  id: 'x',
  fen: '7k/5ppp/8/8/8/8/5PPP/RR4K1 b - - 0 1',
  lances: ['h8g8', 'a1a8'],
  valor: 500,
  temas: ['mateIn1', 'oneMove', 'backRankMate'],
}

const LONGO: Problema = { ...DOIS_MATES, lances: ['h7h6', 'g2g3', 'h8h7', 'a1a7'] }

it('segue a sequência até o fim', () => {
  expect(julgar(LONGO, ['h7h6'], 'g2g3')).toBe('certo')
  expect(julgar(LONGO, ['h7h6'], 'g2g4')).toBe('errado')
  expect(julgar(LONGO, ['h7h6', 'g2g3', 'h8h7'], 'a1a7')).toBe('resolvido')
})

it('aceita qualquer mate, mesmo fora da solução', () => {
  expect(julgar(DOIS_MATES, ['h8g8'], 'a1a8')).toBe('resolvido')
  expect(julgar(DOIS_MATES, ['h8g8'], 'b1b8')).toBe('resolvido')
  expect(julgar(DOIS_MATES, ['h8g8'], 'b1b7')).toBe('errado')
})

it('descreve o problema para quem resolve', () => {
  expect(corDeQuemResolve(DOIS_MATES)).toBe('w')
  expect(solucaoEmSan(DOIS_MATES)).toEqual(['Ra8#'])
  expect(temasEmPortugues(DOIS_MATES)).toEqual(['mate em 1', 'mate do corredor'])
})

it('o tabuleiro parte da posição do problema', () => {
  const estado = calcularEstado({ fen: DOIS_MATES.fen, lances: DOIS_MATES.lances.map(deUci), encerramento: null })
  expect(estado.pecas).toHaveLength(10)
  expect(estado.fim).toEqual({ vencedor: 'w', motivo: 'xeque-mate' })
})
