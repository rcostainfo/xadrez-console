import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, ErroDaApi } from './api'

interface Conta {
  /** Nome de quem entrou, null se ninguém entrou, undefined enquanto não se sabe. */
  eu: string | null | undefined
  semServidor: boolean
  acessar: (acao: 'entrar' | 'registrar', nome: string, senha: string) => Promise<void>
  sair: () => Promise<void>
}

const Contexto = createContext<Conta>(null!)

export const useConta = () => useContext(Contexto)

export function ProvedorDeConta({ children }: { children: ReactNode }) {
  const [eu, setEu] = useState<string | null>()
  const [semServidor, setSemServidor] = useState(false)

  useEffect(() => {
    api<{ nome: string }>('/conta')
      .then(({ nome }) => setEu(nome))
      .catch((erro) => {
        setEu(null)
        setSemServidor(!(erro instanceof ErroDaApi && erro.status === 401))
      })
  }, [])

  const conta = useMemo<Conta>(
    () => ({
      eu,
      semServidor,
      acessar: async (acao, nome, senha) => {
        const resposta = await api<{ nome: string }>(`/conta/${acao}`, { nome, senha })
        setSemServidor(false)
        setEu(resposta.nome)
      },
      sair: async () => {
        await api('/conta/sair', {})
        setEu(null)
      },
    }),
    [eu, semServidor],
  )
  return <Contexto value={conta}>{children}</Contexto>
}
