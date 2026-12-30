import { useEffect, useRef, type Dispatch } from 'react'
import { adversaria, type Acao, type Cor, type Estado, type TipoPeca } from '../jogo/partida'
import { NOME_COR, sanEmPortugues } from '../jogo/nomes'
import type { Tema } from '../temas/tema'
import { Silhueta } from './Silhueta'

const VALOR: Record<TipoPeca, number> = { p: 1, n: 3, b: 3, r: 5, q: 9, k: 0 }

interface Props {
  estado: Estado
  tema: Tema
  lado: Cor
  podeDesfazer: boolean
  despachar: Dispatch<Acao>
}

export function Painel({ estado, tema, lado, podeDesfazer, despachar }: Props) {
  const { fim, vez } = estado
  const nomeDaVez = NOME_COR[vez]

  return (
    <aside className="painel">
      <div className="situacao" role="status">
        {fim ? (
          <>
            <h1>{fim.vencedor ? `Vitória das ${NOME_COR[fim.vencedor]}` : 'Empate'}</h1>
            <p>Por {fim.motivo}</p>
          </>
        ) : (
          <>
            <h1>Vez das {nomeDaVez}</h1>
            <p>{estado.reiEmXeque ? 'O rei está em xeque' : `Lance ${Math.floor(estado.san.length / 2) + 1}`}</p>
          </>
        )}
      </div>

      <div className="capturas">
        <Capturas estado={estado} tema={tema} por={adversaria(lado)} />
        <Capturas estado={estado} tema={tema} por={lado} />
      </div>

      <Lances san={estado.san} />

      <div className="acoes">
        {estado.podeReivindicarEmpate && (
          <button type="button" className="largo" onClick={() => despachar({ tipo: 'reivindicarEmpate' })}>
            Reivindicar empate
          </button>
        )}
        <button type="button" disabled={!podeDesfazer} onClick={() => despachar({ tipo: 'desfazer' })}>
          Desfazer
        </button>
        {fim || estado.san.length === 0 ? (
          <button
            type="button"
            className={fim ? 'principal' : ''}
            disabled={!fim}
            onClick={() => despachar({ tipo: 'nova' })}
          >
            Nova partida
          </button>
        ) : (
          <button type="button" onClick={() => despachar({ tipo: 'desistir' })}>
            Desistir
          </button>
        )}
      </div>
    </aside>
  )
}

function Capturas({ estado, tema, por }: { estado: Estado; tema: Tema; por: Cor }) {
  const capturadas = estado.pecas
    .filter((p) => p.capturada && p.cor !== por)
    .sort((a, b) => VALOR[a.tipo] - VALOR[b.tipo])
  // Conta o que está no tabuleiro, para a promoção também entrar na vantagem.
  const saldo = estado.pecas
    .filter((p) => !p.capturada)
    .reduce((soma, p) => soma + (p.cor === por ? VALOR[p.tipo] : -VALOR[p.tipo]), 0)

  return (
    <div className="linha-capturas">
      <span className="nome">{por === 'w' ? 'Brancas' : 'Pretas'}</span>
      <span className="pecas" role="img" aria-label={`${capturadas.length} peças capturadas`}>
        {capturadas.map((p) => (
          <Silhueta key={p.id} tipo={p.tipo} cor={p.cor} tema={tema} />
        ))}
      </span>
      {saldo > 0 && <span className="saldo">+{saldo}</span>}
    </div>
  )
}

function Lances({ san }: { san: string[] }) {
  const lista = useRef<HTMLOListElement>(null)
  useEffect(() => {
    lista.current?.scrollTo({ top: lista.current.scrollHeight })
  }, [san.length])

  if (san.length === 0) {
    return <p className="lances vazio">Toque em uma peça para ver aonde ela pode ir.</p>
  }
  const pares = Array.from({ length: Math.ceil(san.length / 2) }, (_, i) => san.slice(i * 2, i * 2 + 2))
  return (
    <ol className="lances" ref={lista} tabIndex={0} aria-label="Lances da partida">
      {pares.map((par, i) => (
        <li key={i}>
          <span className="numero">{i + 1}.</span>
          {par.map((lance, j) => (
            <span key={j} className={i * 2 + j === san.length - 1 ? 'atual' : ''}>
              {sanEmPortugues(lance)}
            </span>
          ))}
        </li>
      ))}
    </ol>
  )
}
