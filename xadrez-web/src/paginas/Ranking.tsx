import { useEffect, useState } from 'react'
import { Link } from 'wouter'
import { Pagina } from '../interface/Pagina'
import { api } from '../online/api'
import { useConta } from '../online/conta'
import { CATEGORIAS, type Categoria, type LinhaDoRanking } from '../online/estado'

export function Ranking() {
  const { eu } = useConta()
  const [categoria, setCategoria] = useState<Categoria>('rapida')
  const [tabela, setTabela] = useState<{ categoria: Categoria; linhas: LinhaDoRanking[] } | null>(null)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    let atual = true
    setErro(null)
    api<LinhaDoRanking[]>(`/ranking/${categoria}`)
      .then((linhas) => atual && setTabela({ categoria, linhas }))
      .catch((e: Error) => atual && setErro(e.message))
    return () => {
      atual = false
    }
  }, [categoria])

  const linhas = tabela?.categoria === categoria ? tabela.linhas : null

  return (
    <Pagina titulo="Ranking">
      <div className="alternador" role="group" aria-label="Categoria">
        {CATEGORIAS.map(([id, nome]) => (
          <button key={id} type="button" aria-pressed={categoria === id} onClick={() => setCategoria(id)}>
            {nome}
          </button>
        ))}
      </div>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      {linhas?.length === 0 && (
        <p>
          Ninguém na tabela ainda. O rating de cada jogador é provisório nas primeiras partidas ranqueadas e entra aqui
          quando fica confiável.
        </p>
      )}
      {linhas && linhas.length > 0 && (
        <table className="tabela">
          <thead>
            <tr>
              <th scope="col" className="numero">
                Nº
              </th>
              <th scope="col">Jogador</th>
              <th scope="col" className="numero">
                Rating
              </th>
              <th scope="col" className="numero">
                V / E / D
              </th>
            </tr>
          </thead>
          <tbody>
            {linhas.map((l, i) => (
              <tr key={l.nome} className={l.nome === eu ? 'eu' : ''}>
                <td className="numero">{i + 1}</td>
                <td>
                  <Link href={`/jogador/${l.nome}`}>{l.nome}</Link>
                </td>
                <td className="numero forte">{l.valor}</td>
                <td className="numero">
                  {l.vitorias} / {l.empates} / {l.derrotas}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Pagina>
  )
}
