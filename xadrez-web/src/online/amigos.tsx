import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { api } from './api'
import { aoSerDerrubada, criarConexao } from './conexao'
import { useConta } from './conta'

// Formato de AmigosEndpoints.cs.

export interface Amigo {
  nome: string
  online: boolean
  /** Partida em andamento, para assistir. */
  partida: string | null
  naoLidas: number
}

export interface Mensagem {
  id: number
  de: string
  para: string
  texto: string
  enviadaEm: string
}

/** Recebe cada mensagem nova; null quando a conexão voltou e algo pode ter se perdido. */
type Ouvinte = (mensagem: Mensagem | null) => void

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

/** Tudo o que espera uma atitude minha. */
export const contarPendentes = ({ recebidos, desafios, amigos }: ListaDeAmigos) =>
  recebidos.length + desafios.length + amigos.reduce((soma, a) => soma + a.naoLidas, 0)

export type AcaoDeAmizade = 'pedir' | 'aceitar' | 'remover' | 'bloquear' | 'desbloquear'

interface Contexto {
  /** null enquanto não chega, ou para quem não entrou na conta. */
  lista: ListaDeAmigos | null
  agir: (acao: AcaoDeAmizade, nome: string) => Promise<void>
  atualizar: () => Promise<void>
  /** Acompanha as mensagens até a função devolvida ser chamada. */
  ouvir: (ouvinte: Ouvinte) => () => void
}

const ContextoDeAmigos = createContext<Contexto>(null!)

export const useAmigos = () => useContext(ContextoDeAmigos)

/** Mantém a lista em dia pelo canal de avisos, que também conta aos amigos que estou online. */
export function ProvedorDeAmigos({ children }: { children: ReactNode }) {
  const { eu } = useConta()
  const [lista, setLista] = useState<ListaDeAmigos | null>(null)
  const pedido = useRef(0)
  const ouvintes = useRef(new Set<Ouvinte>())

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
    conexao.on('mensagem', (mensagem: Mensagem) => {
      for (const ouvinte of ouvintes.current) ouvinte(mensagem)
      if (mensagem.de !== eu) void atualizar()
    })
    // O que aconteceu durante uma queda não é reenviado.
    function recuperar() {
      if (encerrado) return
      for (const ouvinte of ouvintes.current) ouvinte(null)
      void atualizar()
    }
    conexao.onreconnected(recuperar)
    aoSerDerrubada(
      conexao,
      () => void iniciar().then(recuperar),
      () => undefined,
    )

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
      ouvir: (ouvinte) => {
        ouvintes.current.add(ouvinte)
        return () => void ouvintes.current.delete(ouvinte)
      },
      agir: async (acao, nome) => {
        await api(`/amigos/${acao}`, { nome })
        await atualizar()
      },
    }),
    [lista, atualizar],
  )
  return <ContextoDeAmigos value={valor}>{children}</ContextoDeAmigos>
}
