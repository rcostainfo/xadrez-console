import { useState, type FormEvent, type ReactNode } from 'react'

interface Props {
  titulo: string
  botao: string
  /** Envia os campos; o erro lançado é mostrado, e o texto devolvido, também. */
  aoEnviar: (campos: Record<string, string>) => Promise<string | void>
  perigoso?: boolean
  children: ReactNode
}

/** Cartão com campos, um botão e o resultado do envio. */
export function Formulario({ titulo, botao, aoEnviar, perigoso, children }: Props) {
  const [aviso, setAviso] = useState<{ texto: string; erro: boolean } | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const formulario = evento.currentTarget
    const campos = Object.fromEntries([...new FormData(formulario)].map(([nome, valor]) => [nome, String(valor)]))
    setAviso(null)
    setEnviando(true)
    try {
      const texto = await aoEnviar(campos)
      if (texto) setAviso({ texto, erro: false })
      formulario.reset()
    } catch (e) {
      setAviso({ texto: (e as Error).message, erro: true })
    }
    setEnviando(false)
  }

  return (
    <form className="cartao" onSubmit={enviar}>
      <h2>{titulo}</h2>
      {children}
      {aviso && (
        <p className={aviso.erro ? 'erro' : 'sucesso'} role={aviso.erro ? 'alert' : 'status'}>
          {aviso.texto}
        </p>
      )}
      <button type="submit" className={perigoso ? 'perigo' : 'principal'} disabled={enviando}>
        {botao}
      </button>
    </form>
  )
}

export function CampoDeSenha({ nome, rotulo, nova = false }: { nome: string; rotulo: string; nova?: boolean }) {
  return (
    <label className="campo">
      {rotulo}
      <input
        name={nome}
        type="password"
        autoComplete={nova ? 'new-password' : 'current-password'}
        required
        maxLength={128}
        minLength={nova ? 8 : undefined}
      />
      {nova && <small>Pelo menos 8 caracteres.</small>}
    </label>
  )
}

export function CampoDeEmail({ rotulo = 'E-mail', opcional = false }: { rotulo?: string; opcional?: boolean }) {
  return (
    <label className="campo">
      {rotulo}
      <input name="email" type="email" autoComplete="email" required={!opcional} maxLength={254} />
      {opcional && <small>Só para recuperar a senha. Enviaremos um link de confirmação.</small>}
    </label>
  )
}
