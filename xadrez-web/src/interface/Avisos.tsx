import { useState, type ReactNode } from 'react'
import { Link, useLocation } from 'wouter'
import { useAmigos } from '../online/amigos'
import { descreverRitmo } from '../online/estado'

/** Desafio ou mensagem que chegou, em qualquer página, menos sobre um tabuleiro online. */
export function Avisos() {
  const [endereco] = useLocation()
  const { lista } = useAmigos()
  const [vistos, setVistos] = useState<string[]>([])
  // As páginas de amigos já mostram tudo.
  if (!lista || endereco.startsWith('/partida/') || endereco.startsWith('/amigos')) return null

  const avisos: { id: string; texto: ReactNode; para: string; botao: string }[] = [
    ...lista.desafios.map((d) => ({
      id: d.partida,
      texto: (
        <>
          <strong>{d.de}</strong> desafia você para uma partida de {descreverRitmo(d)}.
        </>
      ),
      para: `/partida/${d.partida}`,
      botao: 'Ver desafio',
    })),
    ...lista.amigos
      .filter((a) => a.naoLidas > 0)
      .map((a) => ({
        // Uma mensagem a mais é um aviso novo.
        id: `${a.nome} ${a.naoLidas}`,
        texto: (
          <>
            <strong>{a.nome}</strong> mandou {a.naoLidas === 1 ? 'uma mensagem' : `${a.naoLidas} mensagens`}.
          </>
        ),
        para: `/amigos/${a.nome}`,
        botao: 'Ler',
      })),
  ]
  const aviso = avisos.find((a) => !vistos.includes(a.id))
  if (!aviso) return null

  return (
    <aside className="aviso" role="status">
      <p>{aviso.texto}</p>
      <Link href={aviso.para} className="botao principal">
        {aviso.botao}
      </Link>
      <button type="button" onClick={() => setVistos((v) => [...v, aviso.id])}>
        Agora não
      </button>
    </aside>
  )
}
