import { expect, it } from 'vitest'
import { deUci, lanceAoAcaso, lerAvaliacao, Motor, NIVEIS, paraUci } from './motor'
import { calcularEstado, reduzir, REGISTRO_VAZIO, type Lance } from './partida'

function canalFalso() {
  const enviados: string[] = []
  const canal = {
    enviados,
    postMessage: (texto: string) => void enviados.push(texto),
    terminate: () => undefined,
    onmessage: null as Worker['onmessage'],
    onerror: null as Worker['onerror'],
    receber: (data: string) => canal.onmessage!.call(null as never, { data } as MessageEvent),
  }
  return canal
}

it('converte lances de e para UCI', () => {
  for (const texto of ['e2e4', 'a7a8n']) expect(paraUci(deUci(texto))).toBe(texto)
})

it('pede o lance na posição atual e com o nível escolhido', async () => {
  const canal = canalFalso()
  const resposta = new Motor(canal).escolher([deUci('e2e4'), deUci('e7e5')], NIVEIS[2]!)
  expect(canal.enviados).toEqual([
    'uci',
    'setoption name Skill Level value 5',
    'position startpos moves e2e4 e7e5',
    'go depth 5',
  ])
  canal.receber('info depth 5 score cp 30 pv g1f3')
  canal.receber('bestmove g1f3 ponder b8c6')
  expect(await resposta).toEqual({ origem: 'g1', destino: 'f3' })
})

it('não confunde a resposta de uma busca abandonada com a da nova', async () => {
  const canal = canalFalso()
  const motor = new Motor(canal)
  const antiga = motor.escolher([deUci('e2e4')], NIVEIS[4]!)
  const nova = motor.escolher([deUci('d2d4')], NIVEIS[4]!)
  expect(canal.enviados).toContain('stop')
  canal.receber('bestmove e7e5')
  canal.receber('bestmove d7d5')
  expect(paraUci(await antiga)).toBe('e7e5')
  expect(paraUci(await nova)).toBe('d7d5')
})

it('avisa quando o motor não carrega, também nos pedidos seguintes', async () => {
  const canal = canalFalso()
  const motor = new Motor(canal)
  const pedido = motor.escolher([], NIVEIS[0]!)
  canal.onerror!.call(null as never, {} as ErrorEvent)
  await expect(pedido).rejects.toThrow('Não foi possível')
  await expect(motor.escolher([], NIVEIS[0]!)).rejects.toThrow('Não foi possível')
})

it('o lance ao acaso é sempre legal, inclusive na promoção', () => {
  let registro = REGISTRO_VAZIO
  const jogar = (lance: Lance) => (registro = reduzir(registro, { tipo: 'jogar', lance }))
  for (const l of ['a2a4', 'b7b5', 'a4b5', 'a7a6', 'b5a6', 'c8b7', 'a6b7', 'h7h6']) jogar(deUci(l))
  const estado = calcularEstado(registro)
  const lances = Array.from({ length: 100 }, (_, i) => lanceAoAcaso(estado, () => i / 100))
  expect(lances.some((l) => l.promocao === 'q')).toBe(true)
  for (const lance of lances) expect(reduzir(registro, { tipo: 'jogar', lance })).not.toBe(registro)
})

it('avalia com a última linha completa da busca', async () => {
  const canal = canalFalso()
  const motor = new Motor(canal)
  const primeira = motor.avaliar(['e2e4'])
  canal.receber('info depth 1 seldepth 2 multipv 1 score cp 10 nodes 5 pv d7d5')
  canal.receber('info depth 9 seldepth 12 multipv 1 score cp -34 nodes 500 pv e7e5 g1f3')
  canal.receber('info depth 10 score cp 90 lowerbound nodes 900 pv a7a6')
  canal.receber('bestmove e7e5 ponder g1f3')
  expect(await primeira).toEqual({ pontos: -34, mate: null, variante: ['e7e5', 'g1f3'] })

  // Sem avaliação própria, a busca seguinte não pode aproveitar a da anterior.
  const segunda = motor.avaliar([])
  canal.receber('bestmove e2e4')
  await expect(segunda).rejects.toThrow('avaliar')
})

it('lê o mate dos dois lados', () => {
  expect(lerAvaliacao('info depth 5 score mate -2 nodes 9 pv e1f1 d8d1')).toMatchObject({ mate: -2 })
  expect(lerAvaliacao('info string pronto')).toBeNull()
})
