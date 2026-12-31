import { useLocation } from 'wouter'
import { CampoDeEmail, CampoDeSenha, Formulario } from '../interface/Formulario'
import { FormularioDeConta } from '../interface/FormularioDeConta'
import { Pagina } from '../interface/Pagina'
import { api } from '../online/api'
import { useConta } from '../online/conta'

export function Conta() {
  const { eu, dados, site, esquecer } = useConta()
  const [, navegar] = useLocation()
  if (eu === undefined) return null
  if (!dados) {
    return (
      <Pagina titulo="Sua conta">
        <FormularioDeConta chamada="Entre para ver sua conta." />
      </Pagina>
    )
  }

  return (
    <Pagina titulo="Sua conta">
      <p>
        Você entrou como <strong>{dados.nome}</strong>.
      </p>
      {dados.suspensao && (
        <p className="erro" role="alert">
          Sua conta está suspensa: {dados.suspensao}. Você não pode jogar pela internet.
          {site.contato && ` Para contestar, escreva para ${site.contato}.`}
        </p>
      )}
      {site.enviaEmail && (
        <Formulario
          titulo="E-mail"
          botao={dados.email ? 'Trocar e-mail' : 'Adicionar e-mail'}
          aoEnviar={async ({ email, senha }) => {
            await api('/conta/email', { email, senha })
            return `Enviamos um link para ${email}. O e-mail passa a valer quando você abrir o link.`
          }}
        >
          <p>
            {dados.email
              ? `Seu e-mail é ${dados.email}.`
              : 'Você ainda não tem um e-mail confirmado. Sem ele, não dá para recuperar a senha.'}
          </p>
          <CampoDeEmail rotulo="Novo e-mail" />
          <CampoDeSenha nome="senha" rotulo="Sua senha" />
        </Formulario>
      )}
      <Formulario
        titulo="Senha"
        botao="Trocar senha"
        aoEnviar={async ({ atual, nova }) => {
          await api('/conta/senha', { atual, nova })
          return 'Senha trocada. Os outros aparelhos sairão da conta em alguns minutos.'
        }}
      >
        <CampoDeSenha nome="atual" rotulo="Senha atual" />
        <CampoDeSenha nome="nova" rotulo="Nova senha" nova />
      </Formulario>
      <section className="cartao">
        <h2>Seus dados</h2>
        <p>Um arquivo com sua conta, seus ratings, suas partidas, seus problemas, seus amigos, suas conversas e as denúncias que você fez.</p>
        <a className="botao" href="/api/conta/dados" download>
          Baixar meus dados
        </a>
      </section>
      <Formulario
        titulo="Excluir conta"
        botao="Excluir para sempre"
        perigoso
        aoEnviar={async ({ senha }) => {
          await api('/conta/excluir', { senha })
          esquecer()
          navegar('/')
        }}
      >
        <p>
          Apaga seu nome, e-mail, senha e ratings, sem volta. As partidas continuam no histórico dos adversários, mas sem
          o seu nome.
        </p>
        <CampoDeSenha nome="senha" rotulo="Sua senha" />
      </Formulario>
    </Pagina>
  )
}
