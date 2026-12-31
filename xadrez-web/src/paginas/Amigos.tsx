import { useEffect } from 'react'
import { Link } from 'wouter'
import { BotaoDeAmizade } from '../interface/BotaoDeAmizade'
import { Desafiar } from '../interface/Desafiar'
import { Formulario } from '../interface/Formulario'
import { FormularioDeConta } from '../interface/FormularioDeConta'
import { Pagina } from '../interface/Pagina'
import { useAmigos, type ListaDeAmigos } from '../online/amigos'
import { useConta } from '../online/conta'
import { descreverRitmo } from '../online/estado'

export function Amigos() {
  const { eu } = useConta()
  const { lista, agir, atualizar } = useAmigos()
  // Quem está jogando não gera aviso; ao abrir a página, a lista vem atualizada.
  useEffect(() => {
    if (eu) void atualizar()
  }, [eu, atualizar])

  if (eu === undefined) return null
  if (eu === null) {
    return (
      <Pagina titulo="Amigos">
        <FormularioDeConta chamada="Entre para ver seus amigos." />
      </Pagina>
    )
  }

  return (
    <Pagina titulo="Amigos">
      {lista ? <Listas lista={lista} /> : <p role="status">Carregando…</p>}
      <Formulario
        titulo="Adicionar amigo"
        botao="Enviar pedido"
        aoEnviar={async ({ nome }) => {
          await agir('pedir', nome!)
          return 'Pronto. Quando a pessoa aceitar, ela aparece na sua lista.'
        }}
      >
        <label className="campo">
          Nome do jogador
          <input name="nome" required maxLength={20} autoComplete="off" autoCapitalize="none" />
        </label>
      </Formulario>
    </Pagina>
  )
}

function Listas({ lista: { amigos, recebidos, enviados, bloqueados, desafios } }: { lista: ListaDeAmigos }) {
  return (
    <>
      {desafios.length > 0 && (
        <section>
          <h2>Desafios</h2>
          <ul className="pessoas">
            {desafios.map((d) => (
              <li key={d.partida}>
                <span className="quem">
                  <strong>{d.de}</strong>
                  <small>Partida de {descreverRitmo(d)}</small>
                </span>
                <Link href={`/partida/${d.partida}`} className="botao principal">
                  Ver desafio
                </Link>
              </li>
            ))}
          </ul>
        </section>
      )}

      {recebidos.length > 0 && (
        <section>
          <h2>Pedidos de amizade</h2>
          <ul className="pessoas">
            {recebidos.map((nome) => (
              <li key={nome}>
                <Quem nome={nome} />
                <BotaoDeAmizade acao="aceitar" nome={nome} rotulo="Aceitar" className="principal" />
                <BotaoDeAmizade acao="remover" nome={nome} rotulo="Recusar" />
              </li>
            ))}
          </ul>
        </section>
      )}

      {amigos.length === 0 ? (
        <p>Você ainda não tem amigos aqui. Adicione pelo nome ou pelo perfil de quem jogou com você.</p>
      ) : (
        <ul className="pessoas" aria-label="Seus amigos">
          {amigos.map(({ nome, online, partida, naoLidas }) => (
            <li key={nome}>
              <span className={`presenca ${online ? 'conectado' : ''}`} aria-hidden />
              <Quem nome={nome} detalhe={partida ? 'Jogando agora' : online ? 'Online' : 'Offline'} />
              {partida && (
                <Link href={`/partida/${partida}`} className="botao" aria-label={`Assistir à partida de ${nome}`}>
                  Assistir
                </Link>
              )}
              <Link href={`/amigos/${nome}`} className="botao conversar" aria-label={`Conversar com ${nome}`}>
                Conversar{naoLidas > 0 && <span className="contador">{naoLidas}</span>}
              </Link>
              <Desafiar nome={nome} />
            </li>
          ))}
        </ul>
      )}

      {enviados.length > 0 && (
        <section>
          <h2>Pedidos enviados</h2>
          <ul className="pessoas">
            {enviados.map((nome) => (
              <li key={nome}>
                <Quem nome={nome} />
                <BotaoDeAmizade acao="remover" nome={nome} rotulo="Cancelar pedido" />
              </li>
            ))}
          </ul>
        </section>
      )}

      {bloqueados.length > 0 && (
        <section>
          <h2>Bloqueados</h2>
          <ul className="pessoas">
            {bloqueados.map((nome) => (
              <li key={nome}>
                <Quem nome={nome} />
                <BotaoDeAmizade acao="desbloquear" nome={nome} />
              </li>
            ))}
          </ul>
        </section>
      )}
    </>
  )
}

function Quem({ nome, detalhe }: { nome: string; detalhe?: string }) {
  return (
    <span className="quem">
      <Link href={`/jogador/${nome}`}>{nome}</Link>
      {detalhe && <small>{detalhe}</small>}
    </span>
  )
}
