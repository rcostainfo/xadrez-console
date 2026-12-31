import { Link } from 'wouter'
import { Conversa } from '../interface/Conversa'
import { Denunciar } from '../interface/Denunciar'
import { Desafiar } from '../interface/Desafiar'
import { Pagina } from '../interface/Pagina'
import { useAmigos } from '../online/amigos'
import { useConta } from '../online/conta'

export function ComAmigo({ nome }: { nome: string }) {
  const { eu } = useConta()
  const { lista } = useAmigos()
  if (eu === undefined || (eu && !lista)) return null
  const amigo = lista?.amigos.find((a) => a.nome.toLowerCase() === nome.toLowerCase())
  if (!amigo) {
    return (
      <Pagina titulo={nome}>
        <p>{eu ? 'Só dá para conversar com quem é seu amigo.' : 'Entre na sua conta para conversar.'}</p>
        <div className="atalhos">
          <Link href={eu ? `/jogador/${nome}` : '/'} className="botao principal">
            {eu ? 'Ver perfil' : 'Entrar'}
          </Link>
        </div>
      </Pagina>
    )
  }

  return (
    <Pagina titulo={amigo.nome}>
      <p>{amigo.partida ? 'Jogando agora' : amigo.online ? 'Online' : 'Offline: vai ver as mensagens quando voltar.'}</p>
      <Conversa nome={amigo.nome} />
      <div className="atalhos">
        <Desafiar nome={amigo.nome} />
        <Link href={`/jogador/${amigo.nome}`} className="botao">
          Perfil
        </Link>
        <Link href="/amigos" className="botao">
          Todos os amigos
        </Link>
        <Denunciar nome={amigo.nome} />
      </div>
    </Pagina>
  )
}
