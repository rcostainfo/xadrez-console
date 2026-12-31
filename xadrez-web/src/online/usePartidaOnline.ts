import { HubConnectionState, type HubConnection } from '@microsoft/signalr'
import { useCallback, useEffect, useRef, useState } from 'react'
import { aoSerDerrubada, criarConexao, mensagemDe, SESSAO_ACABOU } from './conexao'
import type { CorNoServidor, EstadoPublico, Frase } from './estado'

export interface PartidaRecebida {
  estado: EstadoPublico
  /** Instante local (performance.now) em que o estado chegou; os relógios contam a partir dele. */
  recebidoEm: number
}

export interface FraseDita {
  cor: CorNoServidor
  frase: Frase
}

/** Tempo que uma frase fica na tela. */
const DURACAO_DA_FRASE_MS = 6000

const esperar = (ms: number) => new Promise((pronto) => setTimeout(pronto, ms))

/** Mantém a conexão com uma partida, reconectando sozinha pelo tempo que for preciso. */
export function usePartidaOnline(id: string) {
  const [partida, setPartida] = useState<PartidaRecebida | null>(null)
  const [conectado, setConectado] = useState(false)
  const [erroFatal, setErroFatal] = useState<string | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)
  const [dita, setDita] = useState<FraseDita | null>(null)
  const conexao = useRef<HubConnection | null>(null)

  useEffect(() => {
    let encerrado = false
    const nova = criarConexao('/hub/partida')
    conexao.current = nova

    async function acompanhar() {
      try {
        await nova.invoke('Acompanhar', id)
        if (!encerrado) setConectado(true)
      } catch (erro) {
        // Recusa do servidor é definitiva; queda no meio do caminho cai na reconexão automática.
        if (!encerrado && nova.state === HubConnectionState.Connected) {
          encerrado = true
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
          if (String(erro).includes('401')) return setErroFatal(SESSAO_ACABOU)
          await esperar(2000)
        }
      }
    }

    nova.on('estado', (estado: EstadoPublico) => setPartida({ estado, recebidoEm: performance.now() }))
    nova.on('frase', (cor: CorNoServidor, frase: Frase) => setDita({ cor, frase }))
    nova.onreconnecting(() => setConectado(false))
    nova.onreconnected(acompanhar)
    nova.onclose(() => setConectado(false))
    aoSerDerrubada(
      nova,
      () => void iniciar(),
      () => !encerrado && setErroFatal(SESSAO_ACABOU),
    )
    void iniciar()

    return () => {
      encerrado = true
      void nova.stop()
    }
  }, [id])

  useEffect(() => {
    if (!dita) return
    const fim = setTimeout(() => setDita(null), DURACAO_DA_FRASE_MS)
    return () => clearTimeout(fim)
  }, [dita])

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

  return { partida, dita, conectado, erroFatal, aviso, chamar }
}
