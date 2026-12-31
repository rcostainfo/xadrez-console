import { useRef, useState, type CSSProperties, type KeyboardEvent } from 'react'
import type { PropsTabuleiro } from '../cena/Cena3D'
import { reiDerrotado, type Casa, type Lance } from '../jogo/partida'
import { NOME_COR, NOME_PECA } from '../jogo/nomes'
import { Silhueta } from './Silhueta'

const SETAS: Record<string, [coluna: number, linha: number]> = {
  ArrowLeft: [-1, 0],
  ArrowRight: [1, 0],
  ArrowUp: [0, -1],
  ArrowDown: [0, 1],
}

/** Tabuleiro plano em HTML: funciona sem WebGL, com teclado (setas e Enter) e com leitor de tela. */
export function Tabuleiro2D({ estado, tema, lado, selecionada, destinos, sugestao, aoEscolher }: PropsTabuleiro) {
  const grade = useRef<HTMLDivElement>(null)
  const [foco, setFoco] = useState(lado === 'w' ? 52 : 51)
  const casas = Array.from({ length: 64 }, (_, i) => {
    const n = lado === 'w' ? i : 63 - i
    return `${'abcdefgh'[n % 8]}${8 - Math.floor(n / 8)}` as Casa
  })

  const derrotado = reiDerrotado(estado)

  function navegar(evento: KeyboardEvent) {
    const seta = SETAS[evento.key]
    if (!seta) return
    evento.preventDefault()
    const coluna = Math.min(7, Math.max(0, (foco % 8) + seta[0]))
    const linha = Math.min(7, Math.max(0, Math.floor(foco / 8) + seta[1]))
    const novo = linha * 8 + coluna
    setFoco(novo)
    ;(grade.current?.children[novo] as HTMLElement | undefined)?.focus()
  }

  const estilo = {
    '--ultimo': tema.marcas.ultimo,
    '--destino': tema.marcas.destino,
    '--xeque': tema.marcas.xeque,
  } as CSSProperties

  return (
    <div className="moldura-2d">
      <div className="plano" ref={grade} style={estilo} role="group" aria-label="Tabuleiro" onKeyDown={navegar}>
        {casas.map((casa, i) => {
          const peca = estado.pecas.find((p) => !p.capturada && p.casa === casa)
          const destino = destinos.find((d) => d.casa === casa)
          const classes = [
            'casa',
            (i + Math.floor(i / 8)) % 2 === 0 ? 'clara' : 'escura',
            (casa === estado.ultimo?.origem || casa === estado.ultimo?.destino) && 'ultima',
            casa === estado.reiEmXeque && 'xeque',
            peca && peca.id === derrotado?.id && 'derrotado',
            casa === selecionada && 'selecionada',
            destino && (destino.captura ? 'captura' : 'destino'),
          ]
          const rotulo = [
            casa,
            peca && `${NOME_PECA[peca.tipo]} das ${NOME_COR[peca.cor]}`,
            destino && (destino.captura ? 'pode capturar' : 'destino possível'),
          ]
          return (
            <button
              key={casa}
              type="button"
              className={classes.filter(Boolean).join(' ')}
              aria-label={rotulo.filter(Boolean).join(', ')}
              aria-pressed={casa === selecionada}
              tabIndex={i === foco ? 0 : -1}
              onFocus={() => setFoco(i)}
              onClick={() => aoEscolher(casa)}
            >
              {i % 8 === 0 && <span className="fileira">{casa[1]}</span>}
              {i >= 56 && <span className="coluna">{casa[0]}</span>}
              {peca && <Silhueta tipo={peca.tipo} cor={peca.cor} tema={tema} />}
            </button>
          )
        })}
        {sugestao && <Seta lance={sugestao} casas={casas} />}
      </div>
    </div>
  )
}

function Seta({ lance, casas }: { lance: Lance; casas: Casa[] }) {
  const centro = (casa: Casa) => {
    const i = casas.indexOf(casa)
    return [(i % 8) + 0.5, Math.floor(i / 8) + 0.5] as const
  }
  const [x, y] = centro(lance.origem)
  const [xFim, yFim] = centro(lance.destino)
  const comprimento = Math.hypot(xFim - x, yFim - y)
  const angulo = (Math.atan2(yFim - y, xFim - x) * 180) / Math.PI
  const base = comprimento - 0.4
  return (
    <svg className="seta" viewBox="0 0 8 8" aria-hidden>
      <path
        transform={`translate(${x} ${y}) rotate(${angulo})`}
        d={`M0.3 -0.08H${base}V-0.24L${comprimento} 0L${base} 0.24V0.08H0.3Z`}
      />
    </svg>
  )
}
