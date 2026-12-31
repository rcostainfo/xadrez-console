import { useEffect, useState, type FormEvent } from 'react'
import { Link, useLocation } from 'wouter'
import { FormularioDeConta } from '../interface/FormularioDeConta'
import { SeletorDeTema } from '../interface/SeletorDeTema'
import { Silhueta } from '../interface/Silhueta'
import { api } from '../online/api'
import { useConta } from '../online/conta'
import { descreverRitmo, desfechoDe, type ResumoDaPartida } from '../online/estado'
import { useFila, type Ritmo } from '../online/useFila'
import { useTema } from '../temas'

type Modo = 'ranqueada' | 'convite'

const RITMOS: Record<Modo, [minutos: number, incremento: number][]> = {
  // Os mesmos que o servidor aceita na fila (Ritmo.Ranqueados).
  ranqueada: [
    [1, 0],
    [3, 0],
    [3, 2],
    [5, 0],
    [10, 0],
    [15, 10],
  ],
  convite: [
    [3, 0],
    [3, 2],
    [5, 0],
    [10, 0],
    [15, 10],
    [30, 0],
  ],
}

export function Inicio() {
  const { eu, dados, sair } = useConta()
  const { tema } = useTema()
  return (
    <main className="inicio">
      <header>
        <div className="pecas-capa" aria-hidden>
          {(['r', 'n', 'b', 'q', 'k'] as const).map((tipo) => (
            <Silhueta key={tipo} tipo={tipo} cor="w" tema={tema} />
          ))}
        </div>
        <h1>Xadrez 3D</h1>
        <p>Suba no ranking, chame um amigo por link ou treine com problemas e contra o computador.</p>
        <div className="atalhos">
          <Link href="/ranking" className="botao">
            Ver ranking
          </Link>
          <Link href="/problemas" className="botao">
            Resolver problemas
          </Link>
          <Link href="/computador" className="botao">
            Jogar contra o computador
          </Link>
          <Link href="/local" className="botao">
            Dois no mesmo aparelho
          </Link>
        </div>
        <SeletorDeTema />
      </header>
      <div className="colunas">
        {eu === null && <FormularioDeConta chamada="Com uma conta você joga pela internet." />}
        {eu && (
          <>
            <NovaPartida />
            <MinhasPartidas />
            <p className="sessao">
              <Link href={`/jogador/${eu}`}>
                Perfil de <strong>{eu}</strong>
              </Link>
              <Link href="/conta">Conta</Link>
              {dados?.moderador && <Link href="/moderacao">Moderação</Link>}
              <button type="button" className="discreto" onClick={() => void sair().catch(() => undefined)}>
                Sair
              </button>
            </p>
          </>
        )}
        <p className="rodape">
          <Link href="/regras">Regras</Link>
          <Link href="/privacidade">Privacidade</Link>
        </p>
      </div>
    </main>
  )
}

function NovaPartida() {
  const [, navegar] = useLocation()
  const [modo, setModo] = useState<Modo>('ranqueada')
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const [procurando, setProcurando] = useState<Ritmo | null>(null)
  const naFila = useFila(
    procurando,
    (id) => navegar(`/partida/${id}`),
    (motivo) => {
      setProcurando(null)
      setErro(motivo)
    },
  )

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const dados = new FormData(evento.currentTarget)
    const [minutos, incremento] = String(dados.get('ritmo')).split('+').map(Number) as [number, number]
    setErro(null)
    if (modo === 'ranqueada') {
      setProcurando({ minutos, incremento })
      return
    }
    setEnviando(true)
    try {
      const { id } = await api<{ id: string }>('/partidas', { minutos, incremento, cor: dados.get('cor') || null })
      navegar(`/partida/${id}`)
    } catch (e) {
      setErro((e as Error).message)
      setEnviando(false)
    }
  }

  if (procurando) {
    return (
      <section className="cartao">
        <h2>Procurando adversário</h2>
        <p role="status">
          {naFila
            ? `Partida de ${procurando.minutos}+${procurando.incremento}. Quanto mais você espera, mais aceitamos ratings distantes do seu.`
            : 'Conectando…'}
        </p>
        <Espera />
        <button type="button" onClick={() => setProcurando(null)}>
          Parar de procurar
        </button>
      </section>
    )
  }

  return (
    <form className="cartao" onSubmit={enviar}>
      <h2>Nova partida</h2>
      <div className="alternador" role="group" aria-label="Tipo de partida">
        <button type="button" aria-pressed={modo === 'ranqueada'} onClick={() => setModo('ranqueada')}>
          Ranqueada
        </button>
        <button type="button" aria-pressed={modo === 'convite'} onClick={() => setModo('convite')}>
          Com um amigo
        </button>
      </div>
      <fieldset key={modo}>
        <legend>Minutos + segundos por lance</legend>
        <div className="escolhas">
          {RITMOS[modo].map(([minutos, incremento]) => (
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
      {modo === 'convite' && (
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
      )}
      <p className="nota">
        {modo === 'ranqueada' ? 'Vale rating, com adversário do seu nível.' : 'Partida amistosa por link. Não vale rating.'}
      </p>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      <button type="submit" className="principal" disabled={enviando}>
        {modo === 'ranqueada' ? 'Procurar adversário' : 'Criar convite'}
      </button>
    </form>
  )
}

function Espera() {
  const [segundos, setSegundos] = useState(0)
  useEffect(() => {
    const inicio = performance.now()
    const intervalo = setInterval(() => setSegundos(Math.floor((performance.now() - inicio) / 1000)), 1000)
    return () => clearInterval(intervalo)
  }, [])
  return (
    <span className="espera" role="timer">
      {Math.floor(segundos / 60)}:{String(segundos % 60).padStart(2, '0')}
    </span>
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
  return desfechoDe(p.resultado, p.minhaCor)
}
