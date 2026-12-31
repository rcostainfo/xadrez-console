import { useCallback, useEffect, useLayoutEffect, useRef, useState, type FormEvent } from 'react'
import { api } from '../online/api'
import { useAmigos, type Mensagem } from '../online/amigos'
import { juntar, quando } from '../online/conversa'

/** O mesmo do servidor (ConversasEndpoints.cs). */
const POR_PAGINA = 50

/** Conversa com um amigo. Enquanto está na tela, o que chega é marcado como lido. */
export function Conversa({ nome }: { nome: string }) {
  const { ouvir } = useAmigos()
  const caminho = `/conversas/${encodeURIComponent(nome)}`
  const [mensagens, setMensagens] = useState<Mensagem[] | null>(null)
  const [temAnteriores, setTemAnteriores] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const lista = useRef<HTMLOListElement>(null)

  const buscar = useCallback(
    async (antes?: number) => {
      try {
        const pagina = await api<Mensagem[]>(caminho + (antes ? `?antes=${antes}` : ''))
        setMensagens((atuais) => juntar(atuais ?? [], pagina))
        setTemAnteriores(pagina.length === POR_PAGINA)
      } catch (e) {
        setErro((e as Error).message)
      }
    },
    [caminho],
  )

  useEffect(() => {
    void buscar()
    return ouvir((mensagem) => {
      if (!mensagem) void buscar()
      else if (mensagem.de === nome || mensagem.para === nome) setMensagens((atuais) => juntar(atuais ?? [], [mensagem]))
    })
  }, [buscar, ouvir, nome])

  const ultima = mensagens?.at(-1)
  useLayoutEffect(() => {
    lista.current?.scrollTo({ top: lista.current.scrollHeight })
  }, [ultima?.id])

  useEffect(() => {
    if (ultima?.de !== nome) return
    const marcar = () => {
      if (document.visibilityState === 'visible') void api(`${caminho}/lida`, {}).catch(() => undefined)
    }
    marcar()
    document.addEventListener('visibilitychange', marcar)
    return () => document.removeEventListener('visibilitychange', marcar)
  }, [ultima?.id, ultima?.de, nome, caminho])

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    const formulario = evento.currentTarget
    const texto = String(new FormData(formulario).get('texto'))
    if (!texto.trim()) return
    setErro(null)
    setEnviando(true)
    try {
      const enviada = await api<Mensagem>(caminho, { texto })
      setMensagens((atuais) => juntar(atuais ?? [], [enviada]))
      formulario.reset()
    } catch (e) {
      setErro((e as Error).message)
    }
    setEnviando(false)
  }

  return (
    <div className="conversa">
      <ol ref={lista} tabIndex={0} aria-label={`Conversa com ${nome}`} aria-live="polite">
        {temAnteriores && (
          <li className="anteriores">
            <button type="button" onClick={() => buscar(mensagens?.[0]?.id)}>
              Ver anteriores
            </button>
          </li>
        )}
        {mensagens?.length === 0 && <li className="vazia">Nenhuma mensagem ainda. Diga oi!</li>}
        {mensagens?.map((m) => (
          <li key={m.id} className={m.de === nome ? 'recebida' : 'enviada'}>
            <p>{m.texto}</p>
            <small>{quando(m.enviadaEm)}</small>
          </li>
        ))}
      </ol>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      <form onSubmit={enviar}>
        <input name="texto" aria-label="Mensagem" placeholder="Escreva uma mensagem" maxLength={500} autoComplete="off" />
        <button type="submit" className="principal" disabled={enviando}>
          Enviar
        </button>
      </form>
    </div>
  )
}
