import { useEffect, useState } from 'react'
import { Link, useLocation } from 'wouter'
import { EscolhaDeRitmo, lerEscolhas, RITMOS_RANQUEADOS } from '../interface/Escolhas'
import { Formulario } from '../interface/Formulario'
import { Pagina } from '../interface/Pagina'
import { api } from '../online/api'
import { useConta } from '../online/conta'
import { dataEHora, duracaoEmMinutos, type ResumoDoTorneio } from '../online/torneio'

export function Torneios() {
  const { dados } = useConta()
  const [torneios, setTorneios] = useState<ResumoDoTorneio[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    api<ResumoDoTorneio[]>('/torneios')
      .then(setTorneios)
      .catch((e: Error) => setErro(e.message))
  }, [])

  const abertos = torneios?.filter((t) => t.fase !== 'encerrado') ?? []
  const encerrados = torneios?.filter((t) => t.fase === 'encerrado') ?? []

  return (
    <Pagina titulo="Torneios">
      <p>
        No formato arena, você joga quantas partidas conseguir até o tempo acabar. Vitória vale 2 pontos e empate vale 1.
      </p>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      {torneios && abertos.length === 0 && <p>Nenhum torneio marcado no momento.</p>}
      <Lista torneios={abertos} />
      {encerrados.length > 0 && (
        <>
          <h2>Encerrados</h2>
          <Lista torneios={encerrados} />
        </>
      )}
      {dados?.moderador && <NovoTorneio />}
    </Pagina>
  )
}

function Lista({ torneios }: { torneios: ResumoDoTorneio[] }) {
  if (torneios.length === 0) return null
  return (
    <ul className="torneios">
      {torneios.map((t) => (
        <li key={t.id}>
          <Link href={`/torneios/${t.id}`}>
            <strong>{t.nome}</strong>
            <span className={t.fase === 'emAndamento' ? 'atual' : ''}>
              {t.fase === 'emAndamento' ? 'Acontecendo agora' : dataEHora(t.comecaEm)}
            </span>
            <small>
              {t.minutos}+{t.incremento}, {duracaoEmMinutos(t)} minutos, {t.inscritos}{' '}
              {t.inscritos === 1 ? 'inscrito' : 'inscritos'}
            </small>
          </Link>
        </li>
      ))}
    </ul>
  )
}

function NovoTorneio() {
  const [, navegar] = useLocation()
  return (
    <Formulario
      titulo="Criar torneio"
      botao="Criar torneio"
      aoEnviar={async (campos) => {
        const { minutos, incremento } = lerEscolhas(campos)
        const { id } = await api<{ id: number }>('/moderacao/torneios', {
          nome: campos.nome,
          minutos,
          incremento,
          comecaEm: new Date(campos.comecaEm!).toISOString(),
          duracao: Number(campos.duracao),
        })
        navegar(`/torneios/${id}`)
      }}
    >
      <label className="campo">
        Nome
        <input name="nome" required minLength={3} maxLength={60} autoComplete="off" />
      </label>
      <EscolhaDeRitmo opcoes={RITMOS_RANQUEADOS} />
      <label className="campo">
        Começa em
        <input name="comecaEm" type="datetime-local" required />
        <small>No horário deste aparelho.</small>
      </label>
      <fieldset>
        <legend>Duração em minutos</legend>
        <div className="escolhas">
          {[30, 60, 90, 120, 180, 240].map((minutos) => (
            <label key={minutos}>
              <input type="radio" name="duracao" value={minutos} defaultChecked={minutos === 60} />
              <span>{minutos}</span>
            </label>
          ))}
        </div>
      </fieldset>
    </Formulario>
  )
}
