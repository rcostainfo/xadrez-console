import { useRef, useState } from 'react'
import { useAmigos } from '../online/amigos'
import { FRASES, type Frase } from '../online/estado'
import { Conversa } from './Conversa'

interface Props {
  adversario: string
  desabilitado: boolean
  aoDizer: (frase: Frase) => void
}

/** Conversa livre com um amigo; com desconhecidos, só frases prontas. */
export function MensagensDaPartida({ adversario, desabilitado, aoDizer }: Props) {
  const { lista } = useAmigos()
  const [aberto, setAberto] = useState(false)
  const dialogo = useRef<HTMLDialogElement>(null)
  const amigo = lista?.amigos.find((a) => a.nome === adversario)

  if (amigo) {
    return (
      <>
        <button
          type="button"
          className="largo"
          onClick={() => {
            setAberto(true)
            dialogo.current?.showModal()
          }}
        >
          Conversar{amigo.naoLidas > 0 && <span className="contador">{amigo.naoLidas}</span>}
        </button>
        <dialog
          ref={dialogo}
          className="janela"
          aria-label={`Conversa com ${adversario}`}
          onClose={() => setAberto(false)}
        >
          {aberto && <Conversa nome={adversario} />}
          <button type="button" onClick={() => dialogo.current?.close()}>
            Fechar
          </button>
        </dialog>
      </>
    )
  }

  return (
    <div className="largo frases">
      <button type="button" aria-expanded={aberto} onClick={() => setAberto((a) => !a)}>
        Mandar mensagem
      </button>
      {aberto && (
        <div>
          {FRASES.map(([id, texto]) => (
            <button
              key={id}
              type="button"
              disabled={desabilitado}
              onClick={() => {
                aoDizer(id)
                setAberto(false)
              }}
            >
              {texto}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
