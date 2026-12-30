import { useEffect, useState, type FormEvent } from 'react'
import { Link, useLocation } from 'wouter'
import { FormularioDeConta } from '../interface/FormularioDeConta'
import { Silhueta } from '../interface/Silhueta'
import { api } from '../online/api'
import { useConta } from '../online/conta'
import { corLocal, descreverRitmo, vencedorDe, type ResumoDaPartida } from '../online/estado'
import { classico } from '../temas/classico'

const RITMOS = [
  [3, 0],
  [3, 2],
  [5, 0],
  [10, 0],
  [15, 10],
  [30, 0],
] as const

export function Inicio() {
  const { eu, sair } = useConta()
  return (
    <main className="inicio">
      <header>
        <div className="pecas-capa" aria-hidden>
          {(['r', 'n', 'b', 'q', 'k'] as const).map((tipo) => (
            <Silhueta key={tipo} tipo={tipo} cor="w" tema={classico} />
          ))}
        </div>
        <h1>Xadrez 3D</h1>
        <p>Chame alguém por um link e jogue com relógio, ou use este aparelho para dois.</p>
        <Link href="/local" className="botao">
          Jogar neste aparelho
        </Link>
      </header>
      <div className="colunas">
        {eu === null && <FormularioDeConta chamada="Com uma conta você joga pela internet." />}
        {eu && (
          <>
            <NovoConvite />
            <MinhasPartidas />
            <p className="sessao">
              Você entrou como <strong>{eu}</strong>
              <button type="button" className="discreto" onClick={() => void sair().catch(() => undefined)}>
                Sair
              </button>
            </p>
          </>
        )}
      </div>
    </main>
  )
}

function NovoConvite() {
  const [, navegar] = useLocation()
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function criar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const dados = new FormData(evento.currentTarget)
    const [minutos, incremento] = String(dados.get('ritmo')).split('+').map(Number)
    setErro(null)
    setEnviando(true)
    try {
      const { id } = await api<{ id: string }>('/partidas', { minutos, incremento, cor: dados.get('cor') || null })
      navegar(`/partida/${id}`)
    } catch (e) {
      setErro((e as Error).message)
      setEnviando(false)
    }
  }

  return (
    <form className="cartao" onSubmit={criar}>
      <h2>Convidar para uma partida</h2>
      <fieldset>
        <legend>Minutos + segundos por lance</legend>
        <div className="escolhas">
          {RITMOS.map(([minutos, incremento]) => (
            <label key={`${minutos}+${incremento}`}>
              <input
                type="radio"
                name="ritmo"
                value={`${minutos}+${incremento}`}
                defaultChecked={minutos === 10}
              />
              <span>
                {minutos}+{incremento}
              </span>
            </label>
          ))}
        </div>
      </fieldset>
      <fieldset>
        <legend>Suas peças</legend>
        <div className="escolhas">
          {[
            ['', 'Sortear'],
            ['branca', 'Brancas'],
            ['preta', 'Pretas'],
          ].map(([valor, nome]) => (
            <label key={nome}>
              <input type="radio" name="cor" value={valor} defaultChecked={valor === ''} />
              <span>{nome}</span>
            </label>
          ))}
        </div>
      </fieldset>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      <button type="submit" className="principal" disabled={enviando}>
        Criar convite
      </button>
    </form>
  )
}

function MinhasPartidas() {
  const [partidas, setPartidas] = useState<ResumoDaPartida[] | null>(null)
  useEffect(() => {
    api<ResumoDaPartida[]>('/partidas')
      .then(setPartidas)
      .catch(() => setPartidas(null))
  }, [])

  if (!partidas?.length) return null
  return (
    <section className="cartao">
      <h2>Suas partidas</h2>
      <ul className="partidas">
        {partidas.map((p) => (
          <li key={p.id}>
            <Link href={`/partida/${p.id}`}>
              <span>{p.adversario ?? 'Convite aberto'}</span>
              <span className="ritmo">{descreverRitmo(p)}</span>
              <span className={p.status === 'emAndamento' ? 'atual' : ''}>{resultadoDe(p)}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  )
}

function resultadoDe(p: ResumoDaPartida): string {
  if (p.status === 'aguardando') return 'Aguardando'
  if (p.status === 'emAndamento') return 'Em andamento'
  const vencedor = vencedorDe(p.resultado)
  if (!vencedor) return 'Empate'
  return vencedor === corLocal(p.minhaCor) ? 'Vitória' : 'Derrota'
}
