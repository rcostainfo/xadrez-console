import { useCallback, useEffect, useRef, useState } from 'react'
import { api } from './api'
import { aoSerDerrubada, criarConexao, mensagemDe, SESSAO_ACABOU } from './conexao'
import type { Torneio } from './torneio'

export interface TorneioRecebido {
  torneio: Torneio
  /** Instante local (performance.now) em que chegou; a contagem anda a partir dele. */
  recebidoEm: number
}

/**
 * Torneio sempre em dia para quem está na conta. A conexão também é o que diz ao servidor que a
 * pessoa está na página, pronta para jogar.
 */
export function useTorneio(id: string, eu: string | null | undefined, aoComecarPartida: (id: string) => void) {
  const [recebido, setRecebido] = useState<TorneioRecebido | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [conectado, setConectado] = useState(false)
  const pedido = useRef(0)
  const aoComecar = useRef(aoComecarPartida)
  aoComecar.current = aoComecarPartida

  const atualizar = useCallback(async () => {
    // Respostas podem chegar fora de ordem: só vale a do último pedido.
    const meu = ++pedido.current
    try {
      const torneio = await api<Torneio>(`/torneios/${encodeURIComponent(id)}`)
      if (meu !== pedido.current) return
      setRecebido({ torneio, recebidoEm: performance.now() })
      setErro(null)
    } catch (e) {
      if (meu === pedido.current) setErro((e as Error).message)
    }
  }, [id])

  useEffect(() => void atualizar(), [atualizar, eu])

  useEffect(() => {
    if (!eu) return
    let encerrado = false
    const conexao = criarConexao('/hub/torneio')
    async function acompanhar() {
      try {
        await conexao.invoke('Acompanhar', Number(id))
        if (encerrado) return
        setConectado(true)
        await atualizar()
      } catch (e) {
        if (!encerrado && String(e).includes('HubException')) setErro(mensagemDe(e))
      }
    }
    async function iniciar() {
      while (!encerrado) {
        try {
          await conexao.start()
          return await acompanhar()
        } catch {
          await new Promise((pronto) => setTimeout(pronto, 2000))
        }
      }
    }
    conexao.on('mudou', atualizar)
    conexao.on('partida', (partida: string) => {
      if (!encerrado) aoComecar.current(partida)
    })
    conexao.onreconnecting(() => setConectado(false))
    conexao.onreconnected(acompanhar)
    conexao.onclose(() => setConectado(false))
    aoSerDerrubada(
      conexao,
      () => void iniciar(),
      () => !encerrado && setErro(SESSAO_ACABOU),
    )
    void iniciar()
    return () => {
      encerrado = true
      setConectado(false)
      void conexao.stop()
    }
  }, [id, eu, atualizar])

  return { recebido, erro, conectado, atualizar }
}
