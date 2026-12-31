import { lazy, Suspense, useEffect, useRef, useState, type ReactNode } from 'react'
import { Link } from 'wouter'
import { gravar, ler } from '../jogo/armazenamento'
import { adversaria, type Casa, type Cor, type Estado, type Lance } from '../jogo/partida'
import { somDaMudanca, tocar } from '../jogo/sons'
import { useTema } from '../temas'
import type { Tema } from '../temas/tema'
import { EscolhaPromocao } from './EscolhaPromocao'
import { SeletorDeTema } from './SeletorDeTema'
import { Tabuleiro2D } from './Tabuleiro2D'

// O three.js só é baixado se a visão 3D for usada.
const Cena3D = lazy(() => import('../cena/Cena3D'))

type Visao = '3d' | 'cima' | '2d'

interface Preferencias {
  visao: Visao
  girar: boolean
  leve: boolean
  som: boolean
}

const VISOES: [Visao, string][] = [
  ['3d', '3D'],
  ['cima', 'De cima'],
  ['2d', '2D'],
]
const CHAVE_PREFERENCIAS = 'xadrez.preferencias'
const PADRAO: Preferencias = { visao: '3d', girar: false, leve: false, som: true }

const temWebGL = (() => {
  try {
    return Boolean(document.createElement('canvas').getContext('webgl2'))
  } catch {
    return false
  }
})()
const semMovimento = matchMedia('(prefers-reduced-motion: reduce)').matches

interface Props {
  estado: Estado
  /** Cor de quem olha; null na partida local, em que os dois usam a mesma tela. */
  minhaCor: Cor | null
  podeJogar: boolean
  aoJogar?: (lance: Lance) => void
  /** Lance indicado com uma seta. */
  sugestao?: Lance | null
  /** Conteúdo ao lado do tabuleiro; recebe a cor que está embaixo. */
  children: (lado: Cor, tema: Tema) => ReactNode
}

/** Tabuleiro com seus controles de visão, comum à partida local e à online. */
export function Mesa({ estado, minhaCor, podeJogar, aoJogar, sugestao = null, children }: Props) {
  const { tema } = useTema()
  const [preferencias, setPreferencias] = useState<Preferencias>(() => ({
    ...PADRAO,
    ...ler<Partial<Preferencias>>(CHAVE_PREFERENCIAS),
  }))
  const [escolhida, setEscolhida] = useState<Casa | null>(null)
  const [promovendo, setPromovendo] = useState<Lance | null>(null)
  const [virado, setVirado] = useState(false)
  const [recentralizar, setRecentralizar] = useState(0)

  useEffect(() => gravar(CHAVE_PREFERENCIAS, preferencias), [preferencias])

  const anterior = useRef(estado)
  useEffect(() => {
    const som = somDaMudanca(anterior.current, estado)
    anterior.current = estado
    if (som && preferencias.som) tocar(som, tema.som)
    // Só um lance novo faz barulho; trocar de tema ou ligar o som, não.
  }, [estado])

  const visao = temWebGL ? preferencias.visao : '2d'
  const ladoBase = minhaCor ?? (preferencias.girar ? estado.vez : 'w')
  const lado = virado ? adversaria(ladoBase) : ladoBase
  const tabuleiro = podeJogar ? estado : { ...estado, destinos: new Map() as Estado['destinos'] }
  // A posição pode mudar com uma casa escolhida (desfazer, fim do tempo); ela só vale se ainda tiver lances.
  const selecionada = escolhida && tabuleiro.destinos.has(escolhida) ? escolhida : null
  const destinos = (selecionada && tabuleiro.destinos.get(selecionada)) || []

  const preferir = (mudanca: Partial<Preferencias>) => setPreferencias((p) => ({ ...p, ...mudanca }))

  function jogar(lance: Lance) {
    setEscolhida(null)
    setPromovendo(null)
    aoJogar?.(lance)
  }

  function escolherCasa(casa: Casa) {
    const destino = destinos.find((d) => d.casa === casa)
    if (selecionada && destino) {
      const lance = { origem: selecionada, destino: casa }
      if (destino.promocao) setPromovendo(lance)
      else jogar(lance)
      return
    }
    setEscolhida(casa !== selecionada && tabuleiro.destinos.has(casa) ? casa : null)
  }

  const props = { estado: tabuleiro, tema, lado, selecionada, destinos, sugestao, aoEscolher: escolherCasa } as const

  return (
    <div className="jogo">
      <main className="palco">
        <div className="visao">
          <Link href="/" className="botao">
            Início
          </Link>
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
            <Tabuleiro2D {...props} />
          ) : (
            <Suspense fallback={<p className="carregando">Montando o tabuleiro…</p>}>
              <Cena3D
                {...props}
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
        {children(lado, tema)}
        <div className="opcoes-jogo">
          <SeletorDeTema />
          {!minhaCor && (
            <label>
              <input
                type="checkbox"
                checked={preferencias.girar}
                onChange={(e) => preferir({ girar: e.target.checked })}
              />
              Virar o tabuleiro a cada lance
            </label>
          )}
          <label>
            <input
              type="checkbox"
              checked={preferencias.leve}
              onChange={(e) => preferir({ leve: e.target.checked })}
            />
            Gráficos leves
          </label>
          <label>
            <input type="checkbox" checked={preferencias.som} onChange={(e) => preferir({ som: e.target.checked })} />
            Sons
          </label>
          {!temWebGL && <p>Este navegador não oferece WebGL 2, então só a visão 2D está disponível.</p>}
        </div>
      </div>

      {promovendo && selecionada && (
        <EscolhaPromocao
          cor={estado.vez}
          tema={tema}
          aoEscolher={(promocao) => jogar({ ...promovendo, promocao })}
          aoCancelar={() => setPromovendo(null)}
        />
      )}
    </div>
  )
}
