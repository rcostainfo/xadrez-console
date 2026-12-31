import { useState } from 'react'
import { Link } from 'wouter'
import { CampoDeEmail, CampoDeSenha, Formulario } from '../interface/Formulario'
import { Pagina } from '../interface/Pagina'
import { api } from '../online/api'

/** Dados do link recebido por e-mail, que vêm depois do # para não passarem pelo servidor. */
const lerLink = () => Object.fromEntries(new URLSearchParams(location.hash.slice(1)))

export function EsqueciSenha() {
  return (
    <Pagina titulo="Recuperar a conta">
      <Formulario
        titulo="Esqueci minha senha"
        botao="Enviar link"
        aoEnviar={async ({ email }) => {
          await api('/conta/senha/esqueci', { email })
          return 'Se houver uma conta com esse e-mail confirmado, o link chega em alguns minutos. Olhe também o spam.'
        }}
      >
        <p>Enviaremos um link para você criar outra senha.</p>
        <CampoDeEmail />
      </Formulario>
    </Pagina>
  )
}

export function RedefinirSenha() {
  const [link] = useState(lerLink)
  const [pronto, setPronto] = useState(false)
  return (
    <Pagina titulo="Recuperar a conta">
      {pronto ? (
        <p role="status">
          Senha trocada. <Link href="/conta">Entre com a nova senha</Link>.
        </p>
      ) : (
        <Formulario
          titulo="Criar nova senha"
          botao="Salvar senha"
          aoEnviar={async ({ senha }) => {
            await api('/conta/senha/redefinir', { usuario: link.usuario, codigo: link.codigo, senha })
            setPronto(true)
          }}
        >
          <CampoDeSenha nome="senha" rotulo="Nova senha" nova />
        </Formulario>
      )}
    </Pagina>
  )
}

export function ConfirmarEmail() {
  const [link] = useState(lerLink)
  const [pronto, setPronto] = useState(false)
  return (
    <Pagina titulo="Confirmar e-mail">
      {pronto ? (
        <p role="status">
          E-mail confirmado. <Link href="/">Voltar ao início</Link>.
        </p>
      ) : (
        // Pede um clique: alguns programas de e-mail abrem os links sozinhos para examiná-los.
        <Formulario
          titulo="Falta um clique"
          botao="Confirmar e-mail"
          aoEnviar={async () => {
            await api('/conta/email/confirmar', link)
            setPronto(true)
          }}
        >
          <p>{link.email} passa a servir para recuperar sua senha.</p>
        </Formulario>
      )}
    </Pagina>
  )
}
