import { useEffect, useState } from 'react'
import { aoSerDerrubada, criarConexao, mensagemDe, SESSAO_ACABOU } from './conexao'

export interface Ritmo {
  minutos: number
  incremento: number
}

/** Fica na fila enquanto houver um ritmo. Chama aoEncontrar com o id da partida formada. */
export function useFila(ritmo: Ritmo | null, aoEncontrar: (id: string) => void, aoFalhar: (motivo: string) => void) {
  const [conectado, setConectado] = useState(false)

  useEffect(() => {
    if (!ritmo) return
    let encerrado = false
    const conexao = criarConexao('/hub/fila')

    function falhar(motivo: string) {
      if (encerrado) return
      encerrado = true
      void conexao.stop()
      aoFalhar(motivo)
    }

    async function procurar() {
      try {
        await conexao.invoke('Procurar', ritmo!.minutos, ritmo!.incremento)
        if (!encerrado) setConectado(true)
      } catch (erro) {
        // Se a conexão caiu, a reconexão chama procurar de novo; uma recusa do servidor é definitiva.
        if (String(erro).includes('HubException')) falhar(mensagemDe(erro))
      }
    }

    conexao.on('encontrada', (id: string) => {
      if (!encerrado) aoEncontrar(id)
    })
    conexao.on('substituida', () => falhar('Você começou a procurar em outra janela.'))
    conexao.on('falhou', () => falhar('Não foi possível criar a partida. Tente de novo.'))
    conexao.onreconnecting(() => setConectado(false))
    conexao.onreconnected(procurar)
    function iniciar() {
      if (!encerrado) conexao.start().then(procurar, () => falhar('Sem conexão com o servidor.'))
    }
    conexao.onclose(() => setConectado(false))
    aoSerDerrubada(conexao, iniciar, () => falhar(SESSAO_ACABOU))
    iniciar()

    return () => {
      encerrado = true
      setConectado(false)
      void conexao.stop()
    }
    // As funções vêm sempre do mesmo componente; só a mudança de ritmo deve refazer a conexão.
  }, [ritmo])

  return conectado
}
