import { useEffect, useRef } from 'react'
import { CLASSES, type Classe } from '../jogo/analise'
import { sanEmPortugues } from '../jogo/nomes'

interface Props {
  san: string[]
  /** Quantos lances já foram feitos na posição mostrada; sem ele, todos. */
  posicao?: number
  /** Torna a lista navegável. */
  aoIr?: (posicao: number) => void
  classes?: (Classe | undefined)[]
}

export function Lances({ san, posicao = san.length, aoIr, classes }: Props) {
  const lista = useRef<HTMLOListElement>(null)
  useEffect(() => {
    const ol = lista.current
    const linha = ol?.children[Math.max(0, Math.ceil(posicao / 2) - 1)] as HTMLElement | undefined
    // Rola só a lista: scrollIntoView moveria também o painel em volta.
    if (ol && linha) ol.scrollTo({ top: linha.offsetTop - ol.offsetTop - ol.clientHeight / 2 + linha.offsetHeight / 2 })
  }, [posicao])

  if (san.length === 0) {
    return <p className="lances vazio">Toque em uma peça para ver aonde ela pode ir.</p>
  }
  const pares = Array.from({ length: Math.ceil(san.length / 2) }, (_, i) => san.slice(i * 2, i * 2 + 2))
  return (
    <ol className="lances" ref={lista} tabIndex={aoIr ? -1 : 0} aria-label="Lances da partida">
      {pares.map((par, i) => (
        <li key={i}>
          <span className="numero">{i + 1}.</span>
          {par.map((lance, j) => {
            const indice = i * 2 + j
            const atual = indice === posicao - 1
            const texto = sanEmPortugues(lance)
            if (!aoIr) {
              return (
                <span key={j} className={atual ? 'atual' : ''}>
                  {texto}
                </span>
              )
            }
            const classe = classes?.[indice]
            return (
              <button
                key={j}
                type="button"
                className={atual ? 'atual' : ''}
                aria-current={atual ? 'step' : undefined}
                onClick={() => aoIr(indice + 1)}
              >
                {texto}
                {classe && CLASSES[classe].simbolo && (
                  <span className={`selo ${classe}`} role="img" aria-label={CLASSES[classe].nome}>
                    {CLASSES[classe].simbolo}
                  </span>
                )}
              </button>
            )
          })}
        </li>
      ))}
    </ol>
  )
}
