import { useRef } from 'react'
import { api } from '../online/api'
import { MOTIVOS_DE_DENUNCIA } from '../online/estado'
import { Formulario } from './Formulario'

export function Denunciar({ partida, adversario }: { partida: string; adversario: string }) {
  const dialogo = useRef<HTMLDialogElement>(null)
  return (
    <>
      <button type="button" className="discreto largo" onClick={() => dialogo.current?.showModal()}>
        Denunciar {adversario}
      </button>
      <dialog ref={dialogo} className="denunciar" aria-label={`Denunciar ${adversario}`}>
        <Formulario
          titulo={`Denunciar ${adversario}`}
          botao="Enviar denúncia"
          aoEnviar={async ({ motivo, detalhe }) => {
            await api('/denuncias', { partida, motivo, detalhe })
            return 'Denúncia enviada. A moderação vai avaliar.'
          }}
        >
          <fieldset>
            <legend>O que aconteceu?</legend>
            {MOTIVOS_DE_DENUNCIA.map(([id, nome], i) => (
              <label key={id} className="opcao">
                <input type="radio" name="motivo" value={id} defaultChecked={i === 0} />
                {nome}
              </label>
            ))}
          </fieldset>
          <label className="campo">
            Detalhes (opcional)
            <textarea name="detalhe" rows={3} maxLength={500} />
          </label>
        </Formulario>
        <button type="button" onClick={() => dialogo.current?.close()}>
          Fechar
        </button>
      </dialog>
    </>
  )
}
