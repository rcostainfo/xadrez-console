import { lazy, Suspense, useEffect, useMemo, useReducer, useState } from 'react'
import { EscolhaPromocao } from './interface/EscolhaPromocao'
import { Painel } from './interface/Painel'
import { Tabuleiro2D } from './interface/Tabuleiro2D'
import { carregarPartida, gravar, ler, salvarPartida } from './jogo/armazenamento'
import { adversaria, calcularEstado, reduzir, type Acao, type Casa, type Lance } from './jogo/partida'
import { classico } from './temas/classico'

// O three.js só é baixado se a visão 3D for usada.
const Cena3D = lazy(() => import('./cena/Cena3D'))

type Visao = '3d' | 'cima' | '2d'

interface Preferencias {
  visao: Visao
  girar: boolean
  leve: boolean
}

const VISOES: [Visao, string][] = [
  ['3d', '3D'],
  ['cima', 'De cima'],
  ['2d', '2D'],
]
const CHAVE_PREFERENCIAS = 'xadrez.preferencias'
const PADRAO: Preferencias = { visao: '3d', girar: false, leve: false }

const temWebGL = (() => {
  try {
    return Boolean(document.createElement('canvas').getContext('webgl2'))
  } catch {
    return false
  }
})()
const semMovimento = matchMedia('(prefers-reduced-motion: reduce)').matches

export function App() {
  const tema = classico
  const [registro, despacharRegistro] = useReducer(reduzir, undefined, carregarPartida)
  const estado = useMemo(() => calcularEstado(registro), [registro])
  const [preferencias, setPreferencias] = useState<Preferencias>(() => ({
    ...PADRAO,
    ...ler<Partial<Preferencias>>(CHAVE_PREFERENCIAS),
  }))
  const [selecionada, setSelecionada] = useState<Casa | null>(null)
  const [promovendo, setPromovendo] = useState<Lance | null>(null)
  const [virado, setVirado] = useState(false)
  const [recentralizar, setRecentralizar] = useState(0)

  useEffect(() => salvarPartida(registro), [registro])
  useEffect(() => gravar(CHAVE_PREFERENCIAS, preferencias), [preferencias])

  const visao = temWebGL ? preferencias.visao : '2d'
  const ladoBase = preferencias.girar ? estado.vez : 'w'
  const lado = virado ? adversaria(ladoBase) : ladoBase
  const destinos = (selecionada && estado.destinos.get(selecionada)) || []

  const preferir = (mudanca: Partial<Preferencias>) => setPreferencias((p) => ({ ...p, ...mudanca }))

  function despachar(acao: Acao) {
    setSelecionada(null)
    setPromovendo(null)
    despacharRegistro(acao)
  }

  function escolherCasa(casa: Casa) {
    const destino = destinos.find((d) => d.casa === casa)
    if (selecionada && destino) {
      const lance = { origem: selecionada, destino: casa }
      if (destino.promocao) setPromovendo(lance)
      else despachar({ tipo: 'jogar', lance })
      return
    }
    const podeMover = casa !== selecionada && estado.destinos.has(casa)
    setSelecionada(podeMover ? casa : null)
  }

  const tabuleiro = { estado, tema, lado, selecionada, destinos, aoEscolher: escolherCasa } as const

  return (
    <div className="jogo">
      <main className="palco">
        <div className="visao">
          <div className="alternador" role="group" aria-label="Visão do tabuleiro">
            {VISOES.map(([id, nome]) => (
              <button
                key={id}
                type="button"
                aria-pressed={visao === id}
                disabled={id !== '2d' && !temWebGL}
                onClick={() => {
                  preferir({ visao: id })
                  setRecentralizar((n) => n + 1)
                }}
              >
                {nome}
              </button>
            ))}
          </div>
          <button type="button" onClick={() => setVirado((v) => !v)}>
            Virar
          </button>
        </div>
        <div className="area">
          {visao === '2d' ? (
            <Tabuleiro2D {...tabuleiro} />
          ) : (
            <Suspense fallback={<p className="carregando">Montando o tabuleiro…</p>}>
              <Cena3D
                {...tabuleiro}
                deCima={visao === 'cima'}
                leve={preferencias.leve}
                semMovimento={semMovimento}
                recentralizar={recentralizar}
              />
            </Suspense>
          )}
        </div>
      </main>

      <div className="lateral">
        <Painel
          estado={estado}
          tema={tema}
          lado={lado}
          podeDesfazer={registro.lances.length > 0 || registro.encerramento !== null}
          despachar={despachar}
        />
        <div className="opcoes-jogo">
          <label>
            <input
              type="checkbox"
              checked={preferencias.girar}
              onChange={(e) => preferir({ girar: e.target.checked })}
            />
            Virar o tabuleiro a cada lance
          </label>
          <label>
            <input
              type="checkbox"
              checked={preferencias.leve}
              onChange={(e) => preferir({ leve: e.target.checked })}
            />
            Gráficos leves
          </label>
          {!temWebGL && <p>Este navegador não oferece WebGL 2, então só a visão 2D está disponível.</p>}
        </div>
      </div>

      {promovendo && (
        <EscolhaPromocao
          cor={estado.vez}
          tema={tema}
          aoEscolher={(promocao) => despachar({ tipo: 'jogar', lance: { ...promovendo, promocao } })}
          aoCancelar={() => setPromovendo(null)}
        />
      )}
    </div>
  )
}
