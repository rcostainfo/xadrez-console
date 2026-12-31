import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { api } from './api'
import { criarConexao } from './conexao'
import { useConta } from './conta'

// Formato de AmigosEndpoints.cs.

export interface Amigo {
  nome: string
  online: boolean
  /** Partida em andamento, para assistir. */
  partida: string | null
}

export interface Desafio {
  partida: string
  de: string
  inicialMs: number
  incrementoMs: number
}

export interface ListaDeAmigos {
  amigos: Amigo[]
  recebidos: string[]
  enviados: string[]
  bloqueados: string[]
  desafios: Desafio[]
}

export type Relacao = 'nenhuma' | 'amigo' | 'pedidoEnviado' | 'pedidoRecebido' | 'bloqueado'

export function relacaoCom(lista: ListaDeAmigos, nome: string): Relacao {
  if (lista.amigos.some((a) => a.nome === nome)) return 'amigo'
  if (lista.enviados.includes(nome)) return 'pedidoEnviado'
  if (lista.recebidos.includes(nome)) return 'pedidoRecebido'
  return lista.bloqueados.includes(nome) ? 'bloqueado' : 'nenhuma'
}

export type AcaoDeAmizade = 'pedir' | 'aceitar' | 'remover' | 'bloquear' | 'desbloquear'

interface Contexto {
  /** null enquanto não chega, ou para quem não entrou na conta. */
  lista: ListaDeAmigos | null
  agir: (acao: AcaoDeAmizade, nome: string) => Promise<void>
  atualizar: () => Promise<void>
}

const ContextoDeAmigos = createContext<Contexto>(null!)

export const useAmigos = () => useContext(ContextoDeAmigos)

/** Mantém a lista em dia pelo canal de avisos, que também conta aos amigos que estou online. */
export function ProvedorDeAmigos({ children }: { children: ReactNode }) {
  const { eu } = useConta()
  const [lista, setLista] = useState<ListaDeAmigos | null>(null)
  const pedido = useRef(0)

  const atualizar = useCallback(async () => {
    // Duas buscas podem voltar fora de ordem; só a última vale.
    const este = ++pedido.current
    const nova = await api<ListaDeAmigos>('/amigos').catch(() => null)
    if (nova && este === pedido.current) setLista(nova)
  }, [])

  useEffect(() => {
    if (!eu) return
    let encerrado = false
    const conexao = criarConexao('/hub/avisos')
    conexao.on('amigos', atualizar)
    // O que aconteceu durante uma queda não é reenviado.
    conexao.onreconnected(atualizar)

    async function iniciar() {
      while (!encerrado) {
        try {
          await conexao.start()
          return
        } catch (erro) {
          if (String(erro).includes('401')) return
          await new Promise((pronto) => setTimeout(pronto, 5000))
        }
      }
    }
    void atualizar()
    void iniciar()

    return () => {
      encerrado = true
      pedido.current++
      setLista(null)
      void conexao.stop()
    }
  }, [eu, atualizar])

  const valor = useMemo<Contexto>(
    () => ({
      lista,
      atualizar,
      agir: async (acao, nome) => {
        await api(`/amigos/${acao}`, { nome })
        await atualizar()
      },
    }),
    [lista, atualizar],
  )
  return <ContextoDeAmigos value={valor}>{children}</ContextoDeAmigos>
}
