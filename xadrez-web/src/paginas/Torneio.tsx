import { useEffect, useState } from 'react'
import { Link, useLocation } from 'wouter'
import { FormularioDeConta } from '../interface/FormularioDeConta'
import { Pagina } from '../interface/Pagina'
import { api } from '../online/api'
import { useConta } from '../online/conta'
import {
  contagem,
  dataEHora,
  duracaoEmMinutos,
  podio,
  type Classificado,
  type Torneio as DadosDoTorneio,
} from '../online/torneio'
import { useTorneio } from '../online/useTorneio'

export function Torneio({ id }: { id: string }) {
  const [, navegar] = useLocation()
  const { eu, dados } = useConta()
  const { recebido, erro, conectado, atualizar } = useTorneio(id, eu, (partida) => navegar(`/partida/${partida}`))
  const [falha, setFalha] = useState<string | null>(null)

  if (!recebido) {
    return (
      <Pagina titulo="Torneio">
        {erro ? (
          <p className="erro" role="alert">
            {erro}
          </p>
        ) : (
          <p role="status">Carregando…</p>
        )}
      </Pagina>
    )
  }

  const { torneio, recebidoEm } = recebido
  const encerrado = torneio.fase === 'encerrado'

  async function agir(caminho: string, depois: () => unknown = atualizar) {
    setFalha(null)
    try {
      await api(caminho, {})
      await depois()
    } catch (e) {
      setFalha((e as Error).message)
    }
  }

  return (
    <Pagina titulo={torneio.nome}>
      <p>
        Partidas de {torneio.minutos}+{torneio.incremento} que valem rating, durante {duracaoEmMinutos(torneio)} minutos.{' '}
        {encerrado ? `Terminou em ${dataEHora(torneio.terminaEm)}.` : `Começo: ${dataEHora(torneio.comecaEm)}.`}
      </p>
      {!encerrado && <Contagem torneio={torneio} recebidoEm={recebidoEm} aoZerar={atualizar} />}
      {encerrado && <Podio classificacao={torneio.classificacao} />}

      {(falha ?? erro) && (
        <p className="erro" role="alert">
          {falha ?? erro}
        </p>
      )}
      {eu === null && !encerrado && <FormularioDeConta chamada="Com uma conta você participa do torneio." />}
      {eu && !encerrado && (
        <>
          <p role="status">{situacao(torneio, conectado)}</p>
          <div className="atalhos">
            {torneio.minhaPartida && (
              <Link href={`/partida/${torneio.minhaPartida}`} className="botao principal">
                Voltar à partida
              </Link>
            )}
            {torneio.inscrito ? (
              <button type="button" onClick={() => agir(`/torneios/${id}/sair`)}>
                Sair do torneio
              </button>
            ) : (
              <button type="button" className="principal" onClick={() => agir(`/torneios/${id}/entrar`)}>
                Participar
              </button>
            )}
            {dados?.moderador && torneio.fase === 'agendado' && (
              <Cancelar aoConfirmar={() => agir(`/moderacao/torneios/${id}/cancelar`, () => navegar('/torneios'))} />
            )}
          </div>
        </>
      )}

      <h2>{torneio.fase === 'agendado' ? 'Inscritos' : 'Classificação'}</h2>
      {torneio.classificacao.length === 0 ? (
        <p>Ninguém se inscreveu {encerrado ? 'neste torneio' : 'ainda'}.</p>
      ) : (
        <Classificacao linhas={torneio.classificacao} eu={eu} comPontos={torneio.fase !== 'agendado'} />
      )}
    </Pagina>
  )
}

function situacao(torneio: DadosDoTorneio, conectado: boolean): string {
  if (torneio.minhaPartida) return 'Você tem uma partida em andamento.'
  if (!torneio.inscrito) return 'Você não está participando.'
  if (!conectado) return 'Sem conexão. Tentando de novo…'
  return torneio.fase === 'agendado'
    ? 'Você está inscrito. Esteja nesta página quando começar.'
    : 'Procurando adversário. Fique nesta página: a partida abre sozinha.'
}

function Contagem({ torneio, recebidoEm, aoZerar }: { torneio: DadosDoTorneio; recebidoEm: number; aoZerar: () => void }) {
  const [agora, setAgora] = useState(() => performance.now())
  useEffect(() => {
    const intervalo = setInterval(() => setAgora(performance.now()), 500)
    return () => clearInterval(intervalo)
  }, [])
  const faltam = torneio.faltamMs - Math.max(0, agora - recebidoEm)
  const zerou = faltam <= 0
  useEffect(() => {
    if (!zerou) return
    aoZerar()
    // Se ainda não virou no servidor, a resposta traz uma nova contagem.
  }, [zerou, recebidoEm, aoZerar])
  return (
    <p className="contagem">
      {torneio.fase === 'agendado' ? 'Começa em' : 'Termina em'} <strong role="timer">{contagem(faltam)}</strong>
    </p>
  )
}

function Podio({ classificacao }: { classificacao: Classificado[] }) {
  const lugares = podio(classificacao)
  if (lugares.length === 0) return null
  return (
    <ol className="podio" aria-label="Pódio">
      {lugares.map((c, i) => (
        <li key={c.nome}>
          <span>{i + 1}º lugar</span>
          <strong>{c.nome}</strong>
          <span>
            {c.pontos} {c.pontos === 1 ? 'ponto' : 'pontos'}
          </span>
        </li>
      ))}
    </ol>
  )
}

function Classificacao(props: { linhas: Classificado[]; eu: string | null | undefined; comPontos: boolean }) {
  return (
    <table className="tabela">
      <thead>
        <tr>
          <th scope="col" className="numero">
            Nº
          </th>
          <th scope="col">Jogador</th>
          {props.comPontos && (
            <>
              <th scope="col" className="numero">
                Pontos
              </th>
              <th scope="col" className="numero">
                V / E / D
              </th>
            </>
          )}
        </tr>
      </thead>
      <tbody>
        {props.linhas.map((l, i) => (
          <tr key={l.nome} className={l.nome === props.eu ? 'eu' : ''}>
            <td className="numero">{i + 1}</td>
            <td>
              <Link href={`/jogador/${l.nome}`}>{l.nome}</Link>
              {l.partida && l.nome !== props.eu && (
                <Link href={`/partida/${l.partida}`} className="assistir" aria-label={`Assistir à partida de ${l.nome}`}>
                  Assistir
                </Link>
              )}
            </td>
            {props.comPontos && (
              <>
                <td className="numero forte">{l.pontos}</td>
                <td className="numero">
                  {l.vitorias} / {l.empates} / {l.derrotas}
                </td>
              </>
            )}
          </tr>
        ))}
      </tbody>
    </table>
  )
}

/** Apaga o torneio e as inscrições, então pede um segundo toque. */
function Cancelar({ aoConfirmar }: { aoConfirmar: () => void }) {
  const [confirmando, setConfirmando] = useState(false)
  return (
    <button
      type="button"
      className={confirmando ? 'perigo' : ''}
      onBlur={() => setConfirmando(false)}
      onClick={() => (confirmando ? aoConfirmar() : setConfirmando(true))}
    >
      {confirmando ? 'Confirmar cancelamento' : 'Cancelar torneio'}
    </button>
  )
}
