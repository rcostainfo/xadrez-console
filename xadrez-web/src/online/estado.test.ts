import { describe, expect, it } from 'vitest'
import { comSinal, desfechoDe, escreverLance, formatarTempo, lerLance, minhaCorEm, montarEstado, relogioDe, type EstadoPublico } from './estado'

const partida = (mudancas: Partial<EstadoPublico> = {}): EstadoPublico => ({
  id: 'abc',
  status: 'emAndamento',
  ranqueada: false,
  categoria: 'blitz',
  criador: 'ana',
  brancas: { nome: 'ana', conectado: true, rating: null, variacao: null },
  pretas: { nome: 'beto', conectado: true, rating: null, variacao: null },
  convidado: null,
  torneio: null,
  lances: ['e2e4', 'e7e5'],
  inicialMs: 300_000,
  incrementoMs: 0,
  brancasMs: 300_000,
  pretasMs: 300_000,
  relogioCorrendo: true,
  prazoDoPrimeiroLanceMs: null,
  ofertaDeEmpate: null,
  podeOferecerEmpate: true,
  resultado: 'emAndamento',
  motivo: 'nenhum',
  ...mudancas,
})

describe('montarEstado', () => {
  it('mostra o lance pendente antes da confirmação', () => {
    expect(montarEstado(partida(), 'g1f3')).toMatchObject({ san: ['e4', 'e5', 'Nf3'], vez: 'b' })
  })

  it('deixa o servidor anunciar o fim, mesmo que o mate já esteja no tabuleiro', () => {
    const mate = ['f2f3', 'e7e5', 'g2g4']
    expect(montarEstado(partida({ lances: mate }), 'd8h4').fim).toBeNull()
    const fim = montarEstado(
      partida({ lances: [...mate, 'd8h4'], status: 'terminada', resultado: 'vitoriaDasPretas', motivo: 'xequemate' }),
      null,
    )
    expect(fim.fim).toEqual({ vencedor: 'b', motivo: 'xeque-mate' })
  })

  it('não oferece lances depois do fim por tempo', () => {
    const estado = montarEstado(
      partida({ status: 'terminada', resultado: 'vitoriaDasBrancas', motivo: 'tempoEsgotado' }),
      null,
    )
    expect(estado.fim).toEqual({ vencedor: 'w', motivo: 'tempo esgotado' })
    expect(estado.destinos.size).toBe(0)
  })
})

it('lance vai e volta, com e sem promoção', () => {
  for (const texto of ['e2e4', 'a7a8n']) expect(escreverLance(lerLance(texto))).toBe(texto)
})

it('descreve o desfecho e a variação para cada lado', () => {
  expect(desfechoDe('vitoriaDasBrancas', 'branca')).toBe('Vitória')
  expect(desfechoDe('vitoriaDasBrancas', 'preta')).toBe('Derrota')
  expect(desfechoDe('empate', 'preta')).toBe('Empate')
  expect([12, -7, 0].map(comSinal)).toEqual(['+12', '−7', '±0'])
})

it('sabe quem sou e de quem é o relógio', () => {
  expect([minhaCorEm(partida(), 'ana'), minhaCorEm(partida(), 'beto'), minhaCorEm(partida(), 'eva')]).toEqual(['w', 'b', null])
  expect(relogioDe(partida())).toBe('w')
  expect(relogioDe(partida({ relogioCorrendo: false }))).toBeNull()
})

it.each([
  [300_000, '5:00'],
  [299_001, '5:00'],
  [65_000, '1:05'],
  [20_000, '0:20'],
  [19_950, '0:19.9'],
  [5_040, '0:05.0'],
  [-10, '0:00.0'],
  [3_661_000, '1:01:01'],
])('formata %i ms como %s', (ms, texto) => expect(formatarTempo(ms)).toBe(texto))
