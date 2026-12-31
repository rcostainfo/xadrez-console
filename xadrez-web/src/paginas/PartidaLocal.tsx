import { useEffect, useMemo, useReducer } from 'react'
import { Link } from 'wouter'
import { Mesa } from '../interface/Mesa'
import { Painel } from '../interface/Painel'
import { carregarPartida, salvarPartida } from '../jogo/armazenamento'
import { calcularEstado, reduzir } from '../jogo/partida'

/** Duas pessoas no mesmo aparelho, sem servidor nem relógio. */
export function PartidaLocal() {
  const [registro, despachar] = useReducer(reduzir, undefined, carregarPartida)
  const estado = useMemo(() => calcularEstado(registro), [registro])
  useEffect(() => salvarPartida(registro), [registro])

  const { fim, san } = estado
  const podeDesfazer = registro.lances.length > 0 || registro.encerramento !== null

  return (
    <Mesa estado={estado} minhaCor={null} podeJogar aoJogar={(lance) => despachar({ tipo: 'jogar', lance })}>
      {(lado, tema) => (
        <Painel estado={estado} tema={tema} lado={lado}>
          {estado.podeReivindicarEmpate && (
            <button type="button" className="largo" onClick={() => despachar({ tipo: 'reivindicarEmpate' })}>
              Reivindicar empate
            </button>
          )}
          {fim && san.length > 0 && (
            <Link href="/analise/local" className="botao largo">
              Analisar partida
            </Link>
          )}
          <button type="button" disabled={!podeDesfazer} onClick={() => despachar({ tipo: 'desfazer' })}>
            Desfazer
          </button>
          {fim || san.length === 0 ? (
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
        </Painel>
      )}
    </Mesa>
  )
}
