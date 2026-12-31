import { useState, type PointerEvent } from 'react'
import { CLASSES, type LanceAnalisado, type Nota } from '../jogo/analise'

interface Props {
  /** Uma nota por posição, a começar pela inicial; as que faltam ainda não foram analisadas. */
  notas: Nota[]
  analisados: LanceAnalisado[]
  total: number
  posicao: number
  descrever: (posicao: number) => string
  aoIr: (posicao: number) => void
}

/** Chance de vitória ao longo da partida: a área clara é das brancas, o resto é das pretas. */
export function GraficoDaPartida({ notas, analisados, total, posicao, descrever, aoIr }: Props) {
  const [sob, setSob] = useState<number | null>(null)
  const x = (i: number) => (100 * i) / total
  const pontos = notas.map(({ chance }, i) => `${x(i)} ${100 - chance}`)
  const linha = `M${pontos.join('L')}`

  function posicaoEm(evento: PointerEvent<HTMLElement>) {
    const { left, width } = evento.currentTarget.getBoundingClientRect()
    return Math.max(0, Math.min(notas.length - 1, Math.round(((evento.clientX - left) / width) * total)))
  }

  if (notas.length === 0) return <div className="grafico" />
  return (
    <figure className="grafico-da-partida">
      <div
        className="grafico"
        role="img"
        aria-label={`Chance de vitória ao longo da partida. Na posição mostrada: ${notas[posicao]?.texto ?? 'ainda não analisada'}.`}
        onPointerMove={(e) => setSob(posicaoEm(e))}
        onPointerLeave={() => setSob(null)}
        onPointerUp={(e) => aoIr(posicaoEm(e))}
      >
        <svg viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden>
          <path className="area-das-brancas" d={`${linha}L${x(notas.length - 1)} 100L0 100Z`} />
          <path className="meio" d="M0 50H100" />
        </svg>
        <span className="cursor atual" style={{ left: `${x(posicao)}%` }} />
        {sob !== null && <span className="cursor" style={{ left: `${x(sob)}%` }} />}
        {analisados.map(
          ({ classe }, i) =>
            CLASSES[classe].simbolo && (
              <span
                key={i}
                className={`ponto ${classe}`}
                style={{ left: `${x(i + 1)}%`, top: `${100 - notas[i + 1]!.chance}%` }}
              />
            ),
        )}
        {sob !== null && (
          <span className={`dica ${sob > total / 2 ? 'esquerda' : ''}`} style={{ left: `${x(sob)}%` }}>
            <strong>{notas[sob]!.texto}</strong> {descrever(sob)}
          </span>
        )}
      </div>
      <figcaption>Área clara: chance das brancas. Toque para ir ao lance.</figcaption>
    </figure>
  )
}
