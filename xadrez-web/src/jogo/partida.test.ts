import { describe, expect, it } from 'vitest'
import { calcularEstado, reduzir, REGISTRO_VAZIO, type Casa, type Promocao, type Registro } from './partida'

function jogar(lances: string, inicio: Registro = REGISTRO_VAZIO): Registro {
  return lances
    .split(' ')
    .filter(Boolean)
    .reduce<Registro>((registro, texto) => {
      const proximo = reduzir(registro, {
        tipo: 'jogar',
        lance: {
          origem: texto.slice(0, 2) as Casa,
          destino: texto.slice(2, 4) as Casa,
          ...(texto[4] && { promocao: texto[4] as Promocao }),
        },
      })
      if (proximo === registro) throw new Error(`lance recusado: ${texto}`)
      return proximo
    }, inicio)
}

const peca = (registro: Registro, id: string) => calcularEstado(registro).pecas.find((p) => p.id === id)!

describe('lances', () => {
  it('começa com 32 peças e 20 lances', () => {
    const estado = calcularEstado(REGISTRO_VAZIO)
    expect(estado.pecas).toHaveLength(32)
    expect([...estado.destinos.values()].flat()).toHaveLength(20)
  })

  it('recusa lance ilegal sem mudar o registro', () => {
    const registro = reduzir(REGISTRO_VAZIO, { tipo: 'jogar', lance: { origem: 'e2', destino: 'e5' } })
    expect(registro).toBe(REGISTRO_VAZIO)
  })

  it('mantém a identidade das peças na captura e ao desfazer', () => {
    const registro = jogar('e2e4 d7d5 e4d5')
    expect(peca(registro, 'e2')).toMatchObject({ casa: 'd5', capturada: false })
    expect(peca(registro, 'd7').capturada).toBe(true)

    const desfeito = reduzir(registro, { tipo: 'desfazer' })
    expect(peca(desfeito, 'e2').casa).toBe('e4')
    expect(peca(desfeito, 'd7')).toMatchObject({ casa: 'd5', capturada: false })
  })

  it('remove o peão capturado en passant', () => {
    const registro = jogar('e2e4 a7a6 e4e5 d7d5 e5d6')
    expect(peca(registro, 'd7').capturada).toBe(true)
    expect(peca(registro, 'e2').casa).toBe('d6')
  })

  it('move a torre nos dois roques', () => {
    const registro = jogar('g1f3 d7d6 g2g3 c8d7 f1g2 b8c6 e1g1 e7e6 a2a3 d8e7 a3a4 e8c8')
    expect(peca(registro, 'h1').casa).toBe('f1')
    expect(peca(registro, 'a8').casa).toBe('d8')
  })

  it('exige a escolha da promoção e troca o tipo da peça', () => {
    const antes = jogar('a2a4 b7b5 a4b5 a7a6 b5a6 c8b7 a6b7 h7h6')
    expect(calcularEstado(antes).destinos.get('b7')).toContainEqual({ casa: 'a8', captura: true, promocao: true })
    expect(reduzir(antes, { tipo: 'jogar', lance: { origem: 'b7', destino: 'a8' } })).toBe(antes)
    expect(peca(jogar('b7a8n', antes), 'a2')).toMatchObject({ tipo: 'n', casa: 'a8' })
  })
})

describe('fim de partida', () => {
  const VAI_E_VOLTA = 'g1f3 g8f6 f3g1 f6g8 '

  it('reconhece o xeque-mate e não aceita mais lances', () => {
    const registro = jogar('f2f3 e7e5 g2g4 d8h4')
    const estado = calcularEstado(registro)
    expect(estado.fim).toEqual({ vencedor: 'b', motivo: 'xeque-mate' })
    expect(estado.reiEmXeque).toBe('e1')
    expect(estado.destinos.size).toBe(0)
    expect(reduzir(registro, { tipo: 'desistir' })).toBe(registro)
  })

  it('reconhece o afogamento', () => {
    const registro = jogar(
      'e2e3 a7a5 d1h5 a8a6 h5a5 h7h5 h2h4 a6h6 a5c7 f7f6 c7d7 e8f7 d7b7 d8d3 b7b8 d3h7 b8c8 f7g6 c8e6',
    )
    expect(calcularEstado(registro).fim).toEqual({ vencedor: null, motivo: 'afogamento' })
  })

  it('tripla repetição é reivindicada; quíntupla é automática', () => {
    const duas = jogar(VAI_E_VOLTA)
    expect(reduzir(duas, { tipo: 'reivindicarEmpate' })).toBe(duas)

    const tres = jogar(VAI_E_VOLTA, duas)
    expect(calcularEstado(tres)).toMatchObject({ fim: null, podeReivindicarEmpate: true })
    expect(calcularEstado(reduzir(tres, { tipo: 'reivindicarEmpate' })).fim?.motivo).toBe('tripla repetição')

    expect(calcularEstado(jogar(VAI_E_VOLTA + VAI_E_VOLTA, tres)).fim?.motivo).toBe('quíntupla repetição')
  })

  it('en passant só diferencia a repetição quando a captura é possível', () => {
    const ciclo = 'g8f6 g1f3 f6g8 f3g1 '
    expect(calcularEstado(jogar('e2e4 ' + ciclo + ciclo)).podeReivindicarEmpate).toBe(true)
    const comCaptura = jogar('e2e4 a7a6 e4e5 d7d5 ' + VAI_E_VOLTA + VAI_E_VOLTA)
    expect(calcularEstado(comCaptura).podeReivindicarEmpate).toBe(false)
  })

  it('desistência dá a vitória ao adversário e pode ser desfeita', () => {
    const registro = reduzir(jogar('e2e4'), { tipo: 'desistir' })
    expect(calcularEstado(registro).fim).toEqual({ vencedor: 'w', motivo: 'desistência' })
    expect(calcularEstado(reduzir(registro, { tipo: 'desfazer' }))).toMatchObject({ fim: null, san: ['e4'] })
  })
})
