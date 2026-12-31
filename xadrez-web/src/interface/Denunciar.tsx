import { useRef } from 'react'
import { api } from '../online/api'
import { MOTIVOS_DE_DENUNCIA } from '../online/estado'
import { Formulario } from './Formulario'

/** Denuncia o adversário de uma partida ou, sem ela, o que a pessoa escreveu na conversa. */
export function Denunciar({ nome, partida }: { nome: string; partida?: string }) {
  const dialogo = useRef<HTMLDialogElement>(null)
  // Numa partida não há texto livre, e numa conversa não há jogo.
  const motivos = MOTIVOS_DE_DENUNCIA.filter(([id]) =>
    partida ? id !== 'ofensa' : ['ofensa', 'nomeOfensivo', 'outro'].includes(id),
  )
  return (
    <>
      <button type="button" className="discreto largo" onClick={() => dialogo.current?.showModal()}>
        Denunciar {nome}
      </button>
      <dialog ref={dialogo} className="janela" aria-label={`Denunciar ${nome}`}>
        <Formulario
          titulo={`Denunciar ${nome}`}
          botao="Enviar denúncia"
          aoEnviar={async ({ motivo, detalhe }) => {
            await api('/denuncias', { ...(partida ? { partida } : { conversa: nome }), motivo, detalhe })
            return 'Denúncia enviada. A moderação vai avaliar.'
          }}
        >
          <fieldset>
            <legend>O que aconteceu?</legend>
            {motivos.map(([id, texto], i) => (
              <label key={id} className="opcao">
                <input type="radio" name="motivo" value={id} defaultChecked={i === 0} />
                {texto}
              </label>
            ))}
          </fieldset>
          <label className="campo">
            Detalhes (opcional)
            <textarea name="detalhe" rows={3} maxLength={500} />
          </label>
          {!partida && <p className="nota">As últimas 20 mensagens da conversa vão junto, para a moderação avaliar.</p>}
        </Formulario>
        <button type="button" onClick={() => dialogo.current?.close()}>
          Fechar
        </button>
      </dialog>
    </>
  )
}
