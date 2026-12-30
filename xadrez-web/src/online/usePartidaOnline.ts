import { HubConnectionBuilder, HubConnectionState, LogLevel, type HubConnection } from '@microsoft/signalr'
import { useCallback, useEffect, useRef, useState } from 'react'
import type { EstadoPublico } from './estado'

export interface PartidaRecebida {
  estado: EstadoPublico
  /** Instante local (performance.now) em que o estado chegou; os relógios contam a partir dele. */
  recebidoEm: number
}

const esperar = (ms: number) => new Promise((pronto) => setTimeout(pronto, ms))

/** O SignalR envolve a mensagem do servidor num texto em inglês; aqui fica só a parte útil. */
function mensagemDe(erro: unknown): string {
  const texto = erro instanceof Error ? erro.message : String(erro)
  return /HubException: (.*)$/s.exec(texto)?.[1] ?? 'Sem conexão: a ação não foi enviada. Tente de novo.'
}

/** Mantém a conexão com uma partida, reconectando sozinha pelo tempo que for preciso. */
export function usePartidaOnline(id: string) {
  const [partida, setPartida] = useState<PartidaRecebida | null>(null)
  const [conectado, setConectado] = useState(false)
  const [erroFatal, setErroFatal] = useState<string | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)
  const conexao = useRef<HubConnection | null>(null)

  useEffect(() => {
    let encerrado = false
    const nova = new HubConnectionBuilder()
      .withUrl('/hub/partida')
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: ({ previousRetryCount }) => Math.min(5000, previousRetryCount * 1000),
      })
      .withServerTimeout(15_000)
      .withKeepAliveInterval(5_000)
      .configureLogging(LogLevel.None)
      .build()
    conexao.current = nova

    async function acompanhar() {
      try {
        await nova.invoke('Acompanhar', id)
        if (!encerrado) setConectado(true)
      } catch (erro) {
        // Recusa do servidor é definitiva; queda no meio do caminho cai na reconexão automática.
        if (!encerrado && nova.state === HubConnectionState.Connected) {
          setErroFatal(mensagemDe(erro))
          void nova.stop()
        }
      }
    }

    async function iniciar() {
      while (!encerrado) {
        try {
          await nova.start()
          return await acompanhar()
        } catch (erro) {
          if (encerrado) return
          if (String(erro).includes('401')) return setErroFatal('Sua sessão expirou. Recarregue a página e entre de novo.')
          await esperar(2000)
        }
      }
    }

    nova.on('estado', (estado: EstadoPublico) => setPartida({ estado, recebidoEm: performance.now() }))
    nova.onreconnecting(() => setConectado(false))
    nova.onreconnected(acompanhar)
    void iniciar()

    return () => {
      encerrado = true
      void nova.stop()
    }
  }, [id])

  /** Executa uma ação no servidor. Devolve false, com um aviso na tela, se ela não valeu. */
  const chamar = useCallback(async (metodo: string, ...argumentos: unknown[]): Promise<boolean> => {
    setAviso(null)
    try {
      await conexao.current!.invoke(metodo, ...argumentos)
      return true
    } catch (erro) {
      setAviso(mensagemDe(erro))
      return false
    }
  }, [])

  return { partida, conectado, erroFatal, aviso, chamar }
}
