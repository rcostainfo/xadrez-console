import { useEffect, useRef } from 'react'
import type { Cor, Promocao } from '../jogo/partida'
import { NOME_PECA } from '../jogo/nomes'
import type { Tema } from '../temas/tema'
import { Silhueta } from './Silhueta'

const OPCOES: Promocao[] = ['q', 'r', 'b', 'n']

interface Props {
  cor: Cor
  tema: Tema
  aoEscolher: (tipo: Promocao) => void
  aoCancelar: () => void
}

export function EscolhaPromocao({ cor, tema, aoEscolher, aoCancelar }: Props) {
  const dialogo = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const elemento = dialogo.current!
    elemento.showModal()
    return () => elemento.close()
  }, [])

  return (
    <dialog ref={dialogo} className="promocao" aria-labelledby="titulo-promocao" onCancel={aoCancelar}>
      <h2 id="titulo-promocao">Promover peão para</h2>
      <div className="opcoes">
        {OPCOES.map((tipo) => (
          <button key={tipo} type="button" onClick={() => aoEscolher(tipo)}>
            <Silhueta tipo={tipo} cor={cor} tema={tema} />
            {NOME_PECA[tipo]}
          </button>
        ))}
      </div>
      <button type="button" className="discreto" onClick={aoCancelar}>
        Cancelar
      </button>
    </dialog>
  )
}
