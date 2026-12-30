import { useState, type FormEvent } from 'react'
import { useConta } from '../online/conta'

export function FormularioDeConta({ chamada }: { chamada: string }) {
  const { acessar, semServidor } = useConta()
  const [acao, setAcao] = useState<'entrar' | 'registrar'>('registrar')
  const [erro, setErro] = useState<string | null>(semServidor ? 'O servidor está fora do ar no momento.' : null)
  const [enviando, setEnviando] = useState(false)
  const criando = acao === 'registrar'

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const dados = new FormData(evento.currentTarget)
    setErro(null)
    setEnviando(true)
    try {
      await acessar(acao, String(dados.get('nome')), String(dados.get('senha')))
    } catch (e) {
      setErro((e as Error).message)
      setEnviando(false)
    }
  }

  return (
    <form className="cartao" onSubmit={enviar}>
      <h2>{criando ? 'Criar conta' : 'Entrar'}</h2>
      <p>{chamada}</p>
      <label className="campo">
        Nome de jogador
        <input name="nome" autoComplete="username" autoCapitalize="none" spellCheck={false} required maxLength={20} />
      </label>
      <label className="campo">
        Senha
        <input
          name="senha"
          type="password"
          autoComplete={criando ? 'new-password' : 'current-password'}
          required
          maxLength={128}
          minLength={criando ? 8 : undefined}
        />
        {criando && <small>Pelo menos 8 caracteres. Guarde bem: ainda não há recuperação de senha.</small>}
      </label>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      <button type="submit" className="principal" disabled={enviando}>
        {criando ? 'Criar conta' : 'Entrar'}
      </button>
      <button
        type="button"
        className="discreto"
        onClick={() => {
          setAcao(criando ? 'entrar' : 'registrar')
          setErro(null)
        }}
      >
        {criando ? 'Já tenho conta' : 'Quero criar uma conta'}
      </button>
    </form>
  )
}
