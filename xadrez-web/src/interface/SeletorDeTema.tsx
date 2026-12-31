import type { CSSProperties } from 'react'
import { TEMAS, useTema } from '../temas'
import { Silhueta } from './Silhueta'

/** Amostras dos temas: duas casas do tabuleiro com o cavalo de cada um. */
export function SeletorDeTema() {
  const { tema: atual, escolherTema } = useTema()
  return (
    <fieldset className="temas">
      <legend>Tema</legend>
      <div>
        {TEMAS.map((tema) => (
          <label key={tema.id}>
            <input
              type="radio"
              name="tema"
              value={tema.id}
              checked={tema === atual}
              onChange={() => escolherTema(tema.id)}
            />
            <span
              className="amostra"
              style={
                {
                  '--clara': tema.tabuleiro.clara.base,
                  '--escura': tema.tabuleiro.escura.base,
                  '--brancas': tema.pecas.w.plano.cor,
                  '--contorno-brancas': tema.pecas.w.plano.contorno,
                  '--pretas': tema.pecas.b.plano.cor,
                  '--contorno-pretas': tema.pecas.b.plano.contorno,
                } as CSSProperties
              }
            >
              <Silhueta tipo="n" cor="w" tema={tema} />
              <Silhueta tipo="n" cor="b" tema={tema} />
            </span>
            {tema.nome}
          </label>
        ))}
      </div>
    </fieldset>
  )
}
