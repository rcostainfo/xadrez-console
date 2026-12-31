import { useEffect, useState } from 'react'
import { Link } from 'wouter'
import { Adicionar, BotaoDeAmizade } from '../interface/BotaoDeAmizade'
import { Desafiar } from '../interface/Desafiar'
import { Pagina } from '../interface/Pagina'
import { relacaoCom, useAmigos } from '../online/amigos'
import { api, ErroDaApi } from '../online/api'
import { useConta } from '../online/conta'
import { CATEGORIAS, comSinal, desfechoDe, nomeDaCategoria, type Perfil } from '../online/estado'

export function Jogador({ nome }: { nome: string }) {
  const [perfil, setPerfil] = useState<Perfil | null>(null)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    let atual = true
    api<Perfil>(`/jogadores/${encodeURIComponent(nome)}`)
      .then((p) => atual && setPerfil(p))
      .catch((e: ErroDaApi) => atual && setErro(e.status === 404 ? 'Esse jogador não existe.' : e.message))
    return () => {
      atual = false
    }
  }, [nome])

  if (!perfil) return <Pagina titulo={nome}>{erro && <p role="alert">{erro}</p>}</Pagina>

  return (
    <Pagina titulo={perfil.nome}>
      <p>Joga aqui desde {new Date(perfil.criadoEm).toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' })}</p>
      <Relacao nome={perfil.nome} />
      <dl className="ratings">
        {CATEGORIAS.map(([id, nomeCategoria]) => {
          const r = perfil.ratings.find((x) => x.categoria === id)
          return (
            <div key={id}>
              <dt>{nomeCategoria}</dt>
              <dd>
                <strong>{r ? r.valor : '–'}</strong>
                {r
                  ? `${r.vitorias} V, ${r.empates} E, ${r.derrotas} D${r.provisorio ? ' · provisório' : ''}`
                  : 'Sem partidas ranqueadas'}
              </dd>
            </div>
          )
        })}
        {perfil.problemas && (
          <div>
            <dt>Problemas</dt>
            <dd>
              <strong>{perfil.problemas.valor}</strong>
              {`${perfil.problemas.acertos} certos, ${perfil.problemas.erros} errados`}
              {perfil.problemas.provisorio && ' · provisório'}
            </dd>
          </div>
        )}
      </dl>

      <h2>Últimas partidas</h2>
      {perfil.partidas.length === 0 && <p>Nenhuma partida terminada.</p>}
      <ul className="partidas">
        {perfil.partidas.map((p) => (
          <li key={p.id}>
            <Link href={`/partida/${p.id}`}>
              <span>{p.adversario}</span>
              <span className="ritmo">{p.ranqueada ? nomeDaCategoria(p.categoria) : 'Amistosa'}</span>
              <span>
                {desfechoDe(p.resultado, p.cor)}
                {p.variacao !== null && <strong className="variacao"> {comSinal(p.variacao)}</strong>}
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </Pagina>
  )
}

function Relacao({ nome }: { nome: string }) {
  const { eu } = useConta()
  const { lista } = useAmigos()
  if (!eu || !lista || nome === eu) return null
  const relacao = relacaoCom(lista, nome)
  return (
    <div className="atalhos">
      <Adicionar nome={nome} className="principal" />
      {relacao === 'amigo' && (
        <>
          <Desafiar nome={nome} />
          <Link href={`/amigos/${nome}`} className="botao">
            Conversar
          </Link>
          <BotaoDeAmizade acao="remover" nome={nome} rotulo="Desfazer amizade" confirmar />
        </>
      )}
      {relacao === 'bloqueado' ? (
        <BotaoDeAmizade acao="desbloquear" nome={nome} />
      ) : (
        <BotaoDeAmizade acao="bloquear" nome={nome} confirmar />
      )}
    </div>
  )
}
