import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, ErroDaApi } from './api'

export interface Eu {
  nome: string
  email: string | null
  moderador: boolean
  /** Motivo, se a conta estiver suspensa. */
  suspensao: string | null
}

interface Site {
  /** E-mail de quem responde pelo site. */
  contato: string | null
  enviaEmail: boolean
}

interface Conta {
  /** Nome de quem entrou, null se ninguém entrou, undefined enquanto não se sabe. */
  eu: string | null | undefined
  dados: Eu | null
  site: Site
  semServidor: boolean
  acessar: (acao: 'entrar' | 'registrar', dados: { nome: string; senha: string; email?: string }) => Promise<void>
  sair: () => Promise<void>
  /** A conta deixou de existir ou a sessão acabou. */
  esquecer: () => void
}

const Contexto = createContext<Conta>(null!)

export const useConta = () => useContext(Contexto)

export function ProvedorDeConta({ children }: { children: ReactNode }) {
  const [dados, setDados] = useState<Eu | null>()
  const [site, setSite] = useState<Site>({ contato: null, enviaEmail: false })
  const [semServidor, setSemServidor] = useState(false)

  useEffect(() => {
    api<Eu>('/conta')
      .then(setDados)
      .catch((erro) => {
        setDados(null)
        setSemServidor(!(erro instanceof ErroDaApi && erro.status === 401))
      })
    api<Site>('/site')
      .then(setSite)
      .catch(() => undefined)
  }, [])

  const conta = useMemo<Conta>(
    () => ({
      eu: dados === undefined ? undefined : (dados?.nome ?? null),
      dados: dados ?? null,
      site,
      semServidor,
      acessar: async (acao, credenciais) => {
        const resposta = await api<Eu>(`/conta/${acao}`, credenciais)
        setSemServidor(false)
        setDados(resposta)
      },
      sair: async () => {
        await api('/conta/sair', {})
        setDados(null)
      },
      esquecer: () => setDados(null),
    }),
    [dados, site, semServidor],
  )
  return <Contexto value={conta}>{children}</Contexto>
}
