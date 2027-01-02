import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'

/** Conexão em tempo real que se refaz sozinha pelo tempo que for preciso. */
export const criarConexao = (caminho: string) =>
  new HubConnectionBuilder()
    .withUrl(caminho)
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: ({ previousRetryCount }) => Math.min(5000, previousRetryCount * 1000),
    })
    .withServerTimeout(15_000)
    .withKeepAliveInterval(5_000)
    .configureLogging(LogLevel.None)
    .build()

export const SESSAO_ACABOU = 'Sua sessão acabou. Recarregue a página e entre de novo.'

/**
 * Quedas se refazem sozinhas; aqui trata do fim decidido pelo servidor, como depois de trocar a
 * senha. Quem trocou já tem uma sessão nova e volta na segunda tentativa; os outros são recusados.
 */
export function aoSerDerrubada(conexao: Pick<HubConnection, 'onclose'>, reabrir: () => void, desistir: () => void) {
  let ultima = -Infinity
  conexao.onclose(() => {
    const agora = performance.now()
    if (agora - ultima < 15_000) return desistir()
    ultima = agora
    setTimeout(reabrir, 1000)
  })
}

/** O SignalR envolve a mensagem do servidor num texto em inglês; aqui fica só a parte útil. */
export function mensagemDe(erro: unknown): string {
  const texto = erro instanceof Error ? erro.message : String(erro)
  return /HubException: (.*)$/s.exec(texto)?.[1] ?? 'Sem conexão: a ação não foi enviada. Tente de novo.'
}
