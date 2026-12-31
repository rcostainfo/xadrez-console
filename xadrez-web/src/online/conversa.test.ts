import { expect, it } from 'vitest'
import type { Mensagem } from './amigos'
import { juntar, quando } from './conversa'

const mensagem = (id: number): Mensagem => ({ id, de: 'ana', para: 'beto', texto: `${id}`, enviadaEm: '' })

it('junta sem repetir e na ordem de envio', () => {
  const ids = juntar([mensagem(3), mensagem(4)], [mensagem(4), mensagem(1), mensagem(5)]).map((m) => m.id)
  expect(ids).toEqual([1, 3, 4, 5])
})

it('mostra o dia só quando não foi hoje', () => {
  const agora = new Date(2026, 11, 31, 18, 0)
  expect(quando(new Date(2026, 11, 31, 9, 5).toISOString(), agora)).toBe('09:05')
  expect(quando(new Date(2026, 11, 30, 9, 5).toISOString(), agora)).toBe('30/12 09:05')
})
