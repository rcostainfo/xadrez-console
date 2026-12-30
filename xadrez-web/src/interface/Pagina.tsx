import type { ReactNode } from 'react'
import { Link } from 'wouter'

/** Página de leitura, com caminho de volta. */
export function Pagina({ titulo, children }: { titulo: string; children: ReactNode }) {
  return (
    <main className="pagina">
      <nav>
        <Link href="/" className="botao">
          Início
        </Link>
      </nav>
      <h1>{titulo}</h1>
      {children}
    </main>
  )
}
