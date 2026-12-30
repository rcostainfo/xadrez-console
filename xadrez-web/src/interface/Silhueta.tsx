import type { Cor, TipoPeca } from '../jogo/partida'
import { silhueta } from '../temas/formas'
import type { Tema } from '../temas/tema'

export function Silhueta({ tipo, cor, tema }: { tipo: TipoPeca; cor: Cor; tema: Tema }) {
  const forma = tema.formas[tipo]
  // Aproxima os tamanhos: na escala real o peão ficaria pequeno demais na casa.
  const lado = 0.6 + forma.altura * 0.7
  const topo = -(forma.altura + lado) / 2
  return (
    <svg className={`silhueta ${cor}`} viewBox={`${-lado / 2} ${topo} ${lado} ${lado}`} aria-hidden>
      <path d={silhueta(forma)} transform="scale(1 -1)" />
    </svg>
  )
}
