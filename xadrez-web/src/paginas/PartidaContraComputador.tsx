import { useEffect, useMemo, useReducer, useRef, useState, type FormEvent } from 'react'
import { Link } from 'wouter'
import { Mesa } from '../interface/Mesa'
import { Painel } from '../interface/Painel'
import { carregarContraComputador, gravarContraComputador, type ContraComputador } from '../jogo/armazenamento'
import { lanceAoAcaso, Motor, NIVEIS } from '../jogo/motor'
import { calcularEstado, reduzir, REGISTRO_VAZIO, type Cor, type Lance } from '../jogo/partida'

/** Tempo mínimo da resposta, para o lance do jogador terminar de ser visto. */
const PAUSA_MS = 600

export function PartidaContraComputador() {
  const [partida, setPartida] = useState(carregarContraComputador)
  if (!partida) return <Preparar aoComecar={setPartida} />
  return <EmJogo inicial={partida} aoSair={() => setPartida(null)} />
}

function Preparar({ aoComecar }: { aoComecar: (partida: ContraComputador) => void }) {
  function comecar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const dados = new FormData(evento.currentTarget)
    const cor = (dados.get('cor') || (Math.random() < 0.5 ? 'w' : 'b')) as Cor
    aoComecar({ nivel: String(dados.get('nivel')), cor, registro: REGISTRO_VAZIO })
  }

  return (
    <main className="centro">
      <form className="cartao" onSubmit={comecar}>
        <h2>Jogar contra o computador</h2>
        <fieldset>
          <legend>Nível</legend>
          <div className="escolhas">
            {NIVEIS.map(({ id, nome }) => (
              <label key={id}>
                <input type="radio" name="nivel" value={id} defaultChecked={id === 'facil'} />
                <span>{nome}</span>
              </label>
            ))}
          </div>
        </fieldset>
        <fieldset>
          <legend>Suas peças</legend>
          <div className="escolhas">
            {[
              ['', 'Sortear'],
              ['w', 'Brancas'],
              ['b', 'Pretas'],
            ].map(([valor, nome]) => (
              <label key={nome}>
                <input type="radio" name="cor" value={valor} defaultChecked={valor === ''} />
                <span>{nome}</span>
              </label>
            ))}
          </div>
        </fieldset>
        <p className="nota">Não precisa de conta e não vale rating.</p>
        <button type="submit" className="principal">
          Começar
        </button>
        <Link href="/" className="botao">
          Início
        </Link>
        <p className="nota">
          O computador é o{' '}
          <a href="https://github.com/nmrugg/stockfish.js/tree/v19.0.2">Stockfish.js 19 (código-fonte)</a>, software livre
          sob a <a href="/stockfish/Copying.txt">licença GPL v3</a>.
        </p>
      </form>
    </main>
  )
}

function EmJogo({ inicial, aoSair }: { inicial: ContraComputador; aoSair: () => void }) {
  const { cor: minhaCor } = inicial
  const nivel = NIVEIS.find((n) => n.id === inicial.nivel)!
  const [registro, despachar] = useReducer(reduzir, inicial.registro)
  const estado = useMemo(() => calcularEstado(registro), [registro])
  const [erro, setErro] = useState<string | null>(null)
  const [tentativa, setTentativa] = useState(0)
  const motor = useRef<Motor | null>(null)

  useEffect(() => gravarContraComputador({ ...inicial, registro }), [inicial, registro])
  useEffect(
    () => () => {
      motor.current?.encerrar()
      motor.current = null
    },
    [],
  )

  const { fim, vez } = estado
  const minhaVez = !fim && vez === minhaCor
  const pensando = !fim && !minhaVez

  useEffect(() => {
    if (!pensando) return
    let atual = true
    async function responder() {
      const pausa = new Promise((pronto) => setTimeout(pronto, PAUSA_MS))
      let lance: Lance
      if (Math.random() < nivel.acaso) {
        lance = lanceAoAcaso(estado)
      } else {
        motor.current ??= new Motor()
        lance = await motor.current.escolher(registro.lances, nivel)
      }
      await pausa
      if (atual) despachar({ tipo: 'jogar', lance })
    }
    responder().catch((e: Error) => {
      if (!atual) return
      motor.current?.encerrar()
      motor.current = null
      setErro(e.message)
    })
    return () => {
      atual = false
    }
  }, [pensando, estado, registro, nivel, tentativa])

  // Volta até a minha vez: só o meu lance, ou também a resposta do computador.
  const aDesfazer = registro.encerramento ? 1 : vez === minhaCor ? 2 : 1
  const podeDesfazer = registro.encerramento !== null || registro.lances.length >= aDesfazer + (minhaCor === 'b' ? 1 : 0)

  function desfazer() {
    setErro(null)
    for (let i = 0; i < aDesfazer; i++) despachar({ tipo: 'desfazer' })
  }

  const titulo = fim
    ? !fim.vencedor
      ? 'Empate'
      : fim.vencedor === minhaCor
        ? 'Você venceu'
        : 'Você perdeu'
    : minhaVez
      ? 'Sua vez'
      : 'Computador pensando'

  return (
    <Mesa
      estado={estado}
      minhaCor={minhaCor}
      podeJogar={minhaVez}
      aoJogar={(lance) => despachar({ tipo: 'jogar', lance })}
    >
      {(lado, tema) => (
        <Painel
          estado={estado}
          tema={tema}
          lado={lado}
          titulo={titulo}
          aviso={erro}
          jogador={(cor) => (cor === minhaCor ? 'Você' : `Computador (${nivel.nome})`)}
        >
          {erro && (
            <button
              type="button"
              className="largo principal"
              onClick={() => {
                setErro(null)
                setTentativa((n) => n + 1)
              }}
            >
              Tentar de novo
            </button>
          )}
          {minhaVez && estado.podeReivindicarEmpate && (
            <button type="button" className="largo" onClick={() => despachar({ tipo: 'reivindicarEmpate' })}>
              Reivindicar empate
            </button>
          )}
          {fim && registro.lances.length > 0 && (
            <Link href="/analise/computador" className="botao largo">
              Analisar partida
            </Link>
          )}
          <button type="button" disabled={!podeDesfazer} onClick={desfazer}>
            Desfazer
          </button>
          {fim ? (
            <button
              type="button"
              className="principal"
              onClick={() => {
                gravarContraComputador(null)
                aoSair()
              }}
            >
              Nova partida
            </button>
          ) : (
            <button type="button" disabled={!minhaVez} onClick={() => despachar({ tipo: 'desistir' })}>
              Desistir
            </button>
          )}
        </Painel>
      )}
    </Mesa>
  )
}
