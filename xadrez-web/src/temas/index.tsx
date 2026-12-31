import { createContext, useContext, useLayoutEffect, useMemo, useState, type ReactNode } from 'react'
import { gravar, ler } from '../jogo/armazenamento'
import { classico } from './classico'
import { cyberpunk } from './cyberpunk'
import { egito } from './egito'
import { espacial } from './espacial'
import { gelo } from './gelo'
import { medieval } from './medieval'
import type { Tema } from './tema'

export const TEMAS: readonly Tema[] = [classico, medieval, espacial, gelo, egito, cyberpunk]

const CHAVE = 'xadrez.tema'

interface Escolha {
  tema: Tema
  escolherTema: (id: string) => void
}

const Contexto = createContext<Escolha>({ tema: classico, escolherTema: () => undefined })

export const useTema = () => useContext(Contexto)

const temaDe = (id: string | null) => TEMAS.find((t) => t.id === id) ?? classico

/** Guarda o tema escolhido neste navegador e pinta a interface com as cores dele. */
export function ProvedorDeTema({ children }: { children: ReactNode }) {
  const [tema, setTema] = useState(() => temaDe(ler<string>(CHAVE)))

  useLayoutEffect(() => {
    const { style } = document.documentElement
    for (const [nome, valor] of Object.entries(variaveisDe(tema))) style.setProperty(nome, valor)
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', tema.interface.fundo)
  }, [tema])

  const valor = useMemo(
    () => ({
      tema,
      escolherTema: (id: string) => {
        gravar(CHAVE, id)
        setTema(temaDe(id))
      },
    }),
    [tema],
  )
  return <Contexto value={valor}>{children}</Contexto>
}

function variaveisDe({ interface: cores, tabuleiro, pecas }: Tema): Record<string, string> {
  return {
    '--fundo': cores.fundo,
    '--painel': cores.painel,
    '--elevado': cores.elevado,
    '--linha': cores.linha,
    '--texto': cores.texto,
    '--suave': cores.suave,
    '--destaque': cores.destaque,
    '--sobre-destaque': cores.sobreDestaque,
    '--clara': tabuleiro.clara.base,
    '--escura': tabuleiro.escura.base,
    '--brancas': pecas.w.plano.cor,
    '--contorno-brancas': pecas.w.plano.contorno,
    '--pretas': pecas.b.plano.cor,
    '--contorno-pretas': pecas.b.plano.contorno,
  }
}
