export type OpcaoDeRitmo = readonly [minutos: number, incremento: number]

export const RITMOS_AMISTOSOS: readonly OpcaoDeRitmo[] = [
  [3, 0],
  [3, 2],
  [5, 0],
  [10, 0],
  [15, 10],
  [30, 0],
]

// Os mesmos que o servidor aceita na fila e nos torneios (Ritmo.Ranqueados).
export const RITMOS_RANQUEADOS: readonly OpcaoDeRitmo[] = [
  [1, 0],
  [3, 0],
  [3, 2],
  [5, 0],
  [10, 0],
  [15, 10],
]

export function EscolhaDeRitmo({ opcoes }: { opcoes: readonly OpcaoDeRitmo[] }) {
  return (
    <fieldset>
      <legend>Minutos + segundos por lance</legend>
      <div className="escolhas">
        {opcoes.map(([minutos, incremento]) => (
          <label key={`${minutos}+${incremento}`}>
            <input type="radio" name="ritmo" value={`${minutos}+${incremento}`} defaultChecked={minutos === 10} />
            <span>
              {minutos}+{incremento}
            </span>
          </label>
        ))}
      </div>
    </fieldset>
  )
}

export function EscolhaDeCor() {
  return (
    <fieldset>
      <legend>Suas peças</legend>
      <div className="escolhas">
        {[
          ['', 'Sortear'],
          ['branca', 'Brancas'],
          ['preta', 'Pretas'],
        ].map(([valor, nome]) => (
          <label key={nome}>
            <input type="radio" name="cor" value={valor} defaultChecked={valor === ''} />
            <span>{nome}</span>
          </label>
        ))}
      </div>
    </fieldset>
  )
}

/** Lê os campos acima no formato que o servidor espera. */
export function lerEscolhas(campos: Record<string, unknown>) {
  const [minutos, incremento] = String(campos.ritmo).split('+').map(Number) as [number, number]
  return { minutos, incremento, cor: campos.cor || null }
}
