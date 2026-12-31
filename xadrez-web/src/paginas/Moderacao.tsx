import { useCallback, useEffect, useState } from 'react'
import { Link } from 'wouter'
import { Formulario } from '../interface/Formulario'
import { Pagina } from '../interface/Pagina'
import { api, ErroDaApi } from '../online/api'
import { MOTIVOS_DE_DENUNCIA, type MotivoDaDenuncia } from '../online/estado'

interface Caso {
  nome: string
  criadoEm: string
  analise: { partidas: number; lances: number; perdaMedia: number; acerto: number } | null
  suspeita: boolean
  denuncias: {
    /** null se a denúncia é de uma conversa. */
    partida: string | null
    autor: string
    motivo: MotivoDaDenuncia
    detalhe: string | null
    /** Fim da conversa denunciada. */
    trecho: { de: string; texto: string }[] | null
    criadaEm: string
  }[]
}

interface Painel {
  casos: Caso[]
  suspensos: { nome: string; motivo: string; desde: string }[]
}

const data = (texto: string) => new Date(texto).toLocaleDateString('pt-BR')

export function Moderacao() {
  const [painel, setPainel] = useState<Painel | null>(null)
  const [erro, setErro] = useState<string | null>(null)

  const carregar = useCallback(
    () =>
      api<Painel>('/moderacao')
        .then(setPainel)
        .catch((e: ErroDaApi) =>
          setErro([401, 404].includes(e.status) ? 'Esta página é só para a moderação.' : e.message),
        ),
    [],
  )
  useEffect(() => void carregar(), [carregar])

  async function decidir(nome: string, suspender: boolean, motivo?: string) {
    await api('/moderacao/decidir', { nome, suspender, motivo })
    await carregar()
  }

  return (
    <Pagina titulo="Moderação">
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      {painel?.casos.length === 0 && <p>Nenhum caso para avaliar.</p>}
      {painel?.casos.map((caso) => (
        <Formulario
          key={caso.nome}
          titulo={caso.nome}
          botao="Suspender"
          perigoso
          aoEnviar={({ motivo }) => decidir(caso.nome, true, motivo)}
        >
          <p>
            Conta de {data(caso.criadoEm)}. <Link href={`/jogador/${caso.nome}`}>Ver perfil e partidas</Link>
          </p>
          {caso.analise && (
            <p>
              {caso.suspeita && <strong>Análise suspeita. </strong>}
              Em {caso.analise.partidas} {caso.analise.partidas === 1 ? 'partida ranqueada' : 'partidas ranqueadas'} e{' '}
              {caso.analise.lances} lances, escolheu o lance do motor em {Math.round(caso.analise.acerto * 100)}% das vezes
              e perdeu {(caso.analise.perdaMedia / 100).toLocaleString('pt-BR', { maximumFractionDigits: 2 })} peão por
              lance.
            </p>
          )}
          {caso.denuncias.length > 0 && (
            <ul className="denuncias">
              {caso.denuncias.map((d) => (
                <li key={`${d.partida}${d.autor}`}>
                  <strong>{MOTIVOS_DE_DENUNCIA.find(([id]) => id === d.motivo)![1]}</strong>, por {d.autor} em{' '}
                  {data(d.criadaEm)}. {d.partida && <Link href={`/partida/${d.partida}`}>Ver partida</Link>}
                  {d.detalhe && <blockquote>{d.detalhe}</blockquote>}
                  {d.trecho && (
                    <details>
                      <summary>Ler o fim da conversa</summary>
                      <dl className="trecho">
                        {d.trecho.map((fala, i) => (
                          <div key={i}>
                            <dt>{fala.de}</dt>
                            <dd>{fala.texto}</dd>
                          </div>
                        ))}
                      </dl>
                    </details>
                  )}
                </li>
              ))}
            </ul>
          )}
          <label className="campo">
            Motivo da suspensão
            <input name="motivo" required maxLength={200} />
            <small>O jogador vai ler este texto.</small>
          </label>
          <button type="button" onClick={() => decidir(caso.nome, false).catch((e: Error) => setErro(e.message))}>
            Arquivar sem punir
          </button>
        </Formulario>
      ))}

      {painel && painel.suspensos.length > 0 && (
        <>
          <h2>Suspensos</h2>
          <ul className="denuncias">
            {painel.suspensos.map((s) => (
              <li key={s.nome}>
                <strong>{s.nome}</strong>, desde {data(s.desde)}: {s.motivo}{' '}
                <button
                  type="button"
                  onClick={() =>
                    api('/moderacao/reativar', { nome: s.nome })
                      .then(carregar)
                      .catch((e: Error) => setErro(e.message))
                  }
                >
                  Reativar
                </button>
              </li>
            ))}
          </ul>
        </>
      )}
    </Pagina>
  )
}
