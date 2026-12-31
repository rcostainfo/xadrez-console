import { useState } from 'react'
import { Link, useLocation } from 'wouter'
import { useAmigos } from '../online/amigos'
import { descreverRitmo } from '../online/estado'

/** Desafio recebido, mostrado em qualquer página, menos sobre um tabuleiro online. */
export function AvisoDeDesafio() {
  const [endereco] = useLocation()
  const { lista } = useAmigos()
  const [vistos, setVistos] = useState<string[]>([])
  const desafio = lista?.desafios.find((d) => !vistos.includes(d.partida))
  // A página de amigos já mostra todos.
  if (!desafio || endereco.startsWith('/partida/') || endereco === '/amigos') return null

  return (
    <aside className="aviso" role="status">
      <p>
        <strong>{desafio.de}</strong> desafia você para uma partida de {descreverRitmo(desafio)}.
      </p>
      <Link href={`/partida/${desafio.partida}`} className="botao principal">
        Ver desafio
      </Link>
      <button type="button" onClick={() => setVistos((v) => [...v, desafio.partida])}>
        Agora não
      </button>
    </aside>
  )
}
