import { useEffect, useRef, type ReactNode } from 'react'
import { adversaria, type Cor, type Estado, type TipoPeca } from '../jogo/partida'
import { NOME_COR, sanEmPortugues } from '../jogo/nomes'
import type { Tema } from '../temas/tema'
import { Silhueta } from './Silhueta'

const VALOR: Record<TipoPeca, number> = { p: 1, n: 3, b: 3, r: 5, q: 9, k: 0 }

interface Props {
  estado: Estado
  tema: Tema
  lado: Cor
  titulo?: string
  detalhe?: string
  /** Identificação de cada lado; sem ela, aparece só a cor. */
  jogador?: (cor: Cor) => ReactNode
  relogio?: (cor: Cor) => ReactNode
  aviso?: string | null
  /** Botões da partida. */
  children: ReactNode
}

export function Painel({ estado, tema, lado, titulo, detalhe, jogador, relogio, aviso, children }: Props) {
  const linha = (cor: Cor) => (
    <div className="jogador">
      <span className="nome">{jogador?.(cor) ?? (cor === 'w' ? 'Brancas' : 'Pretas')}</span>
      <Capturas estado={estado} tema={tema} por={cor} />
      {relogio?.(cor)}
    </div>
  )

  return (
    <aside className="painel">
      <div className="situacao" role="status">
        <h1>{titulo ?? tituloDe(estado)}</h1>
        <p>{detalhe ?? detalheDe(estado)}</p>
      </div>
      <div>
        {linha(adversaria(lado))}
        {linha(lado)}
      </div>
      <Lances san={estado.san} />
      {aviso && (
        <p className="erro" role="alert">
          {aviso}
        </p>
      )}
      <div className="acoes">{children}</div>
    </aside>
  )
}

function tituloDe({ fim, vez }: Estado): string {
  if (!fim) return `Vez das ${NOME_COR[vez]}`
  return fim.vencedor ? `Vitória das ${NOME_COR[fim.vencedor]}` : 'Empate'
}

function detalheDe({ fim, reiEmXeque, san }: Estado): string {
  if (fim) return `Por ${fim.motivo}`
  return reiEmXeque ? 'O rei está em xeque' : `Lance ${Math.floor(san.length / 2) + 1}`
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
    <>
      <span className="pecas" role="img" aria-label={`${capturadas.length} peças capturadas`}>
        {capturadas.map((p) => (
          <Silhueta key={p.id} tipo={p.tipo} cor={p.cor} tema={tema} />
        ))}
      </span>
      {saldo > 0 && <span className="saldo">+{saldo}</span>}
    </>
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
