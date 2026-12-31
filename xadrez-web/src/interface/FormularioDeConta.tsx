import { useState } from 'react'
import { Link } from 'wouter'
import { useConta } from '../online/conta'
import { CampoDeEmail, CampoDeSenha, Formulario } from './Formulario'

export function FormularioDeConta({ chamada }: { chamada: string }) {
  const { acessar, semServidor, site } = useConta()
  const [acao, setAcao] = useState<'entrar' | 'registrar'>('registrar')
  const criando = acao === 'registrar'
  const titulo = criando ? 'Criar conta' : 'Entrar'

  return (
    <>
      <Formulario
        key={acao}
        titulo={titulo}
        botao={titulo}
        aoEnviar={({ nome, senha, email }) => acessar(acao, { nome: nome!, senha: senha!, ...(email && { email }) })}
      >
        <p>{chamada}</p>
        {semServidor && (
          <p className="erro" role="alert">
            O servidor está fora do ar no momento.
          </p>
        )}
        <label className="campo">
          Nome de jogador
          <input name="nome" autoComplete="username" autoCapitalize="none" spellCheck={false} required maxLength={20} />
        </label>
        <CampoDeSenha nome="senha" rotulo="Senha" nova={criando} />
        {criando && site.enviaEmail && <CampoDeEmail rotulo="E-mail (opcional)" opcional />}
        {criando && (
          <p className="nota">
            Ao criar a conta, você aceita as <Link href="/regras">regras do site</Link> e a{' '}
            <Link href="/privacidade">política de privacidade</Link>.
          </p>
        )}
        {!criando && site.enviaEmail && <Link href="/esqueci-senha">Esqueci minha senha</Link>}
      </Formulario>
      <button type="button" className="discreto" onClick={() => setAcao(criando ? 'entrar' : 'registrar')}>
        {criando ? 'Já tenho conta' : 'Quero criar uma conta'}
      </button>
    </>
  )
}
