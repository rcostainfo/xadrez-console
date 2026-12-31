import { useRef } from 'react'
import { useLocation } from 'wouter'
import { api } from '../online/api'
import { EscolhaDeCor, EscolhaDeRitmo, lerEscolhas, RITMOS_AMISTOSOS } from './Escolhas'
import { Formulario } from './Formulario'

export function Desafiar({ nome }: { nome: string }) {
  const dialogo = useRef<HTMLDialogElement>(null)
  const [, navegar] = useLocation()
  return (
    <>
      <button type="button" className="principal" aria-label={`Desafiar ${nome}`} onClick={() => dialogo.current?.showModal()}>
        Desafiar
      </button>
      <dialog ref={dialogo} className="janela" aria-label={`Desafiar ${nome}`}>
        <Formulario
          titulo={`Desafiar ${nome}`}
          botao="Enviar desafio"
          aoEnviar={async (campos) => {
            const { id } = await api<{ id: string }>('/amigos/desafiar', { nome, ...lerEscolhas(campos) })
            navegar(`/partida/${id}`)
          }}
        >
          <EscolhaDeRitmo opcoes={RITMOS_AMISTOSOS} />
          <EscolhaDeCor />
          <p className="nota">Partida amistosa: não vale rating. O desafio vale por 24 horas.</p>
        </Formulario>
        <button type="button" onClick={() => dialogo.current?.close()}>
          Fechar
        </button>
      </dialog>
    </>
  )
}
