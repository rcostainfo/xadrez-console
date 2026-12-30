import { useEffect, useReducer } from 'react'
import { formatarTempo } from '../online/estado'

interface Props {
  /** Tempo restante no instante recebidoEm. */
  ms: number
  recebidoEm: number
  correndo: boolean
}

export function Relogio({ ms, recebidoEm, correndo }: Props) {
  const [, atualizar] = useReducer((n: number) => n + 1, 0)
  useEffect(() => {
    if (!correndo) return
    const intervalo = setInterval(atualizar, 100)
    return () => clearInterval(intervalo)
  }, [correndo])

  const restante = correndo ? ms - (performance.now() - recebidoEm) : ms
  const classes = ['relogio', correndo && 'correndo', restante < 20_000 && 'acabando']
  return (
    <span className={classes.filter(Boolean).join(' ')} role="timer">
      {formatarTempo(restante)}
    </span>
  )
}
