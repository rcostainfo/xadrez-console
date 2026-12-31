import { useEffect, useMemo, useState } from 'react'
import { classificar, corDoLance, notaDe, notaFinal, type Nota } from './analise'
import { Motor } from './motor'

/** Avalia todas as posições da partida, uma por vez, entregando as notas conforme ficam prontas. */
export function useAnalise(lances: string[]) {
  const [notas, setNotas] = useState<Nota[]>([])
  const [erro, setErro] = useState<string | null>(null)
  const [tentativa, setTentativa] = useState(0)

  useEffect(() => {
    let atual = true
    const motor = new Motor()
    async function analisar() {
      for (let i = 0; i <= lances.length && atual; i++) {
        const feitos = lances.slice(0, i)
        const fim = i === lances.length ? notaFinal(feitos) : null
        const nota = fim ?? notaDe(await motor.avaliar(feitos), corDoLance(i))
        if (atual) setNotas((anteriores) => [...anteriores, nota])
      }
      motor.encerrar()
    }
    setNotas([])
    setErro(null)
    analisar().catch((e: Error) => atual && setErro(e.message))
    return () => {
      atual = false
      motor.encerrar()
    }
  }, [lances, tentativa])

  const analisados = useMemo(
    () =>
      notas
        .slice(1)
        .map((depois, i) => classificar(lances[i]!, corDoLance(i), notas[i]!, depois)),
    [notas, lances],
  )
  return { notas, analisados, erro, tentarDeNovo: () => setTentativa((n) => n + 1) }
}
