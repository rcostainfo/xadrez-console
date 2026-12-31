import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { aoSerDerrubada } from './conexao'

beforeEach(() => void vi.useFakeTimers())
afterEach(() => void vi.useRealTimers())

it('volta uma vez depois de derrubada e desiste se for recusada em seguida', () => {
  let derrubar = () => {}
  const [reabrir, desistir] = [vi.fn(), vi.fn()]
  aoSerDerrubada({ onclose: (aviso) => void (derrubar = aviso) }, reabrir, desistir)

  derrubar()
  vi.advanceTimersByTime(1000)
  expect([reabrir, desistir].map((f) => f.mock.calls.length)).toEqual([1, 0])
  derrubar()
  vi.advanceTimersByTime(1000)
  expect([reabrir, desistir].map((f) => f.mock.calls.length)).toEqual([1, 1])

  // Muito depois, é outro acontecimento.
  vi.advanceTimersByTime(60_000)
  derrubar()
  vi.advanceTimersByTime(1000)
  expect([reabrir, desistir].map((f) => f.mock.calls.length)).toEqual([2, 1])
})
