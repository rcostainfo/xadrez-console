import { useEffect, useEffectEvent, useMemo, useState } from 'react'
import { Link } from 'wouter'
import { GraficoDaPartida } from '../interface/GraficoDaPartida'
import { Lances } from '../interface/Lances'
import { Mesa } from '../interface/Mesa'
import { CLASSES, corDoLance, precisao, sanDaVariante, type Classe } from '../jogo/analise'
import { carregarContraComputador, carregarPartida } from '../jogo/armazenamento'
import { deUci, NIVEIS, paraUci } from '../jogo/motor'
import { sanEmPortugues } from '../jogo/nomes'
import { calcularEstado, type Cor } from '../jogo/partida'
import { useAnalise } from '../jogo/useAnalise'
import { api, ErroDaApi } from '../online/api'
import { useConta } from '../online/conta'
import { minhaCorEm, type EstadoPublico } from '../online/estado'

interface Partida {
  lances: string[]
  nomes: Record<Cor, string>
  minhaCor: Cor | null
  /** Endereço da partida analisada. */
  volta: string
}

/** Quantos lances da melhor sequência aparecem no comentário. */
const TAMANHO_DA_VARIANTE = 5
const RESUMO: Classe[] = ['melhor', 'bom', 'imprecisao', 'erro', 'erroGrave']

/** Análise de uma partida: "local", "computador" ou o código de uma partida online terminada. */
export function Analise({ origem }: { origem: string }) {
  const { eu } = useConta()
  const [online, setOnline] = useState<EstadoPublico | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const guardada = useMemo(() => lerGuardada(origem), [origem])

  useEffect(() => {
    if (guardada !== undefined) return
    let atual = true
    api<EstadoPublico>(`/partidas/${encodeURIComponent(origem)}`)
      .then((p) => atual && setOnline(p))
      .catch(
        (e: ErroDaApi) => atual && setErro(e.status === 404 ? 'Ela não existe ou ainda não terminou.' : e.message),
      )
    return () => {
      atual = false
    }
  }, [origem, guardada])

  const partida = useMemo(
    (): Partida | null | undefined =>
      online && eu !== undefined
        ? {
            lances: online.lances,
            nomes: { w: online.brancas!.nome, b: online.pretas!.nome },
            minhaCor: eu ? minhaCorEm(online, eu) : null,
            volta: `/partida/${online.id}`,
          }
        : guardada,
    [online, guardada, eu],
  )

  if (partida?.lances.length) return <Analisada partida={partida} />
  if (partida === undefined && !erro) {
    return (
      <main className="centro">
        <p role="status">Abrindo a partida…</p>
      </main>
    )
  }
  return (
    <main className="centro">
      <div className="cartao">
        <h2>Não há partida para analisar</h2>
        <p>{erro ?? 'Jogue uma partida até o fim e volte aqui.'}</p>
        <Link href="/" className="botao principal">
          Voltar ao início
        </Link>
      </div>
    </main>
  )
}

/** Partida salva neste navegador; undefined se a origem é online, null se não há uma. */
function lerGuardada(origem: string): Partida | null | undefined {
  if (origem === 'local') {
    const { lances } = carregarPartida()
    return { lances: lances.map(paraUci), nomes: { w: 'Brancas', b: 'Pretas' }, minhaCor: null, volta: '/local' }
  }
  if (origem !== 'computador') return undefined
  const partida = carregarContraComputador()
  if (!partida) return null
  const computador = `Computador (${NIVEIS.find((n) => n.id === partida.nivel)!.nome})`
  return {
    lances: partida.registro.lances.map(paraUci),
    nomes: partida.cor === 'w' ? { w: 'Você', b: computador } : { w: computador, b: 'Você' },
    minhaCor: partida.cor,
    volta: '/computador',
  }
}

function Analisada({ partida: { lances, nomes, minhaCor, volta } }: { partida: Partida }) {
  const [posicao, setPosicao] = useState(0)
  const [mostrarMelhor, setMostrarMelhor] = useState(true)
  const { notas, analisados, erro, tentarDeNovo } = useAnalise(lances)

  const registro = useMemo(() => lances.map(deUci), [lances])
  const san = useMemo(() => calcularEstado({ lances: registro, encerramento: null }).san, [registro])
  const estado = useMemo(
    () => calcularEstado({ lances: registro.slice(0, posicao), encerramento: null }),
    [registro, posicao],
  )
  const classes = useMemo(() => analisados.map((a) => a.classe), [analisados])
  const pronta = notas.length === lances.length + 1

  const ir = (nova: number) => setPosicao(Math.max(0, Math.min(lances.length, nova)))
  const temErro = (i: number) => classes[i] !== undefined && CLASSES[classes[i]].simbolo !== ''
  // Com uma cor minha, só os meus erros interessam.
  const proximoErro = lances.findIndex(
    (_, i) => i >= posicao && temErro(i) && (!minhaCor || corDoLance(i) === minhaCor),
  )

  const aoTeclar = useEffectEvent((evento: KeyboardEvent) => {
    // Os controles que usam as setas (tabuleiro 2D, seletor de tema) têm preferência.
    if (evento.defaultPrevented || evento.target instanceof HTMLInputElement) return
    if (evento.key === 'ArrowLeft') ir(posicao - 1)
    if (evento.key === 'ArrowRight') ir(posicao + 1)
  })
  useEffect(() => {
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [])

  const nota = notas[posicao]
  const melhor = nota?.variante[0]

  return (
    <Mesa
      estado={estado}
      minhaCor={minhaCor ?? 'w'}
      podeJogar={false}
      sugestao={mostrarMelhor && melhor ? deUci(melhor) : null}
    >
      {() => (
        <aside className="painel analise">
          <div className="situacao">
            <h1>Análise</h1>
            <p>
              {nomes.w} x {nomes.b}
            </p>
          </div>

          {erro ? (
            <>
              <p className="erro" role="alert">
                {erro}
              </p>
              <button type="button" className="principal" onClick={tentarDeNovo}>
                Tentar de novo
              </button>
            </>
          ) : (
            !pronta && (
              <label className="progresso">
                Analisando os lances…
                <progress max={lances.length + 1} value={notas.length} />
              </label>
            )
          )}

          <Comentario
            nota={nota?.texto}
            titulo={posicao === 0 ? 'Posição inicial' : descreverLance(san, posicao)}
            classe={classes[posicao - 1]}
            melhor={
              posicao > 0 && notas[posicao - 1]
                ? () =>
                    sanDaVariante(
                      lances.slice(0, posicao - 1),
                      notas[posicao - 1]!.variante.slice(0, TAMANHO_DA_VARIANTE),
                    )
                : null
            }
          />

          <div className="passos">
            <button type="button" aria-label="Início da partida" disabled={posicao === 0} onClick={() => ir(0)}>
              «
            </button>
            <button type="button" aria-label="Lance anterior" disabled={posicao === 0} onClick={() => ir(posicao - 1)}>
              ‹
            </button>
            <button
              type="button"
              aria-label="Próximo lance"
              disabled={posicao === lances.length}
              onClick={() => ir(posicao + 1)}
            >
              ›
            </button>
            <button
              type="button"
              aria-label="Fim da partida"
              disabled={posicao === lances.length}
              onClick={() => ir(lances.length)}
            >
              »
            </button>
            <button type="button" className="largo" disabled={proximoErro < 0} onClick={() => ir(proximoErro + 1)}>
              Próximo erro
            </button>
          </div>

          <GraficoDaPartida
            notas={notas}
            analisados={analisados}
            total={lances.length}
            posicao={posicao}
            descrever={(i) => (i === 0 ? 'no início' : `após ${descreverLance(san, i)}`)}
            aoIr={ir}
          />
          <Lances san={san} posicao={posicao} aoIr={ir} classes={classes} />

          {pronta && (
            <table className="tabela resumo">
              <thead>
                <tr>
                  <th />
                  <th className="numero">{nomes.w}</th>
                  <th className="numero">{nomes.b}</th>
                </tr>
              </thead>
              <tbody>
                <tr className="forte">
                  <td>Precisão</td>
                  {(['w', 'b'] as const).map((cor) => {
                    const valor = precisao(analisados, cor)
                    return (
                      <td key={cor} className="numero">
                        {valor === null ? '–' : `${Math.round(valor)}%`}
                      </td>
                    )
                  })}
                </tr>
                {RESUMO.map((classe) => (
                  <tr key={classe}>
                    <td>{CLASSES[classe].plural}</td>
                    {(['w', 'b'] as const).map((cor) => (
                      <td key={cor} className="numero">
                        {classes.filter((c, i) => c === classe && corDoLance(i) === cor).length}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <div className="opcoes-jogo">
            <label>
              <input type="checkbox" checked={mostrarMelhor} onChange={(e) => setMostrarMelhor(e.target.checked)} />
              Seta com o melhor lance a seguir
            </label>
          </div>
          <Link href={volta} className="botao">
            Voltar à partida
          </Link>
        </aside>
      )}
    </Mesa>
  )
}

interface PropsComentario {
  titulo: string
  nota: string | undefined
  classe: Classe | undefined
  /** Calcula a melhor sequência no lugar do lance jogado. */
  melhor: (() => string[]) | null
}

function Comentario({ titulo, nota, classe, melhor }: PropsComentario) {
  const simbolo = classe && CLASSES[classe].simbolo
  return (
    <div className="comentario" role="status">
      <p>
        <strong>{titulo}</strong>
        {nota && <span className="nota-da-posicao">{nota}</span>}
      </p>
      <p>
        {simbolo && (
          <span className={`selo ${classe}`} aria-hidden>
            {simbolo}
          </span>
        )}
        {classe ? CLASSES[classe].nome : posicaoSemClasse(nota)}
        {simbolo && melhor && (
          <>
            . Era melhor <strong>{sanEmPortugues(melhor()[0]!)}</strong>
            <span className="continuacao"> {melhor().slice(1).map(sanEmPortugues).join(' ')}</span>
          </>
        )}
      </p>
    </div>
  )
}

const posicaoSemClasse = (nota: string | undefined) => (nota ? 'Avance para ver cada lance.' : 'Ainda não analisado.')

/** "12. Cf3" ou "12… Cf6". */
function descreverLance(san: string[], posicao: number): string {
  const numero = Math.ceil(posicao / 2)
  return `${numero}${posicao % 2 ? '.' : '…'} ${sanEmPortugues(san[posicao - 1]!)}`
}
