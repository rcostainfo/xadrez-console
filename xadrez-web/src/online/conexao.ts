import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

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

/** O SignalR envolve a mensagem do servidor num texto em inglês; aqui fica só a parte útil. */
export function mensagemDe(erro: unknown): string {
  const texto = erro instanceof Error ? erro.message : String(erro)
  return /HubException: (.*)$/s.exec(texto)?.[1] ?? 'Sem conexão: a ação não foi enviada. Tente de novo.'
}
