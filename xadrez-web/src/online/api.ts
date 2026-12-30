/** Chama a API do servidor. Em caso de erro, lança uma mensagem pronta para mostrar ao jogador. */
export async function api<T>(caminho: string, corpo?: unknown): Promise<T> {
  let resposta: Response
  try {
    resposta = await fetch(`/api${caminho}`, {
      method: corpo === undefined ? 'GET' : 'POST',
      ...(corpo !== undefined && {
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(corpo),
      }),
    })
  } catch {
    throw new ErroDaApi('Sem conexão com o servidor.', 0)
  }
  if (!resposta.ok) {
    const problema = (await resposta.json().catch(() => null)) as { title?: string } | null
    const padrao =
      resposta.status === 429
        ? 'Muitas tentativas. Espere um minuto e tente de novo.'
        : 'O servidor não respondeu como esperado. Tente de novo.'
    throw new ErroDaApi(resposta.status === 400 ? (problema?.title ?? padrao) : padrao, resposta.status)
  }
  return (resposta.status === 204 ? undefined : await resposta.json()) as T
}

export class ErroDaApi extends Error {
  constructor(
    mensagem: string,
    readonly status: number,
  ) {
    super(mensagem)
  }
}
