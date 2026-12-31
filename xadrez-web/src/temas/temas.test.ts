import { describe, expect, it } from 'vitest'
import { criarGeometria, criarGeometriaDeClique } from '../cena/geometria'
import { TEMAS } from '.'
import { silhueta } from './formas'

function luminancia(cor: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(cor.slice(i, i + 2), 16) / 255
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
  }) as [number, number, number]
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}

function contraste(a: string, b: string): number {
  const [menor, maior] = [luminancia(a), luminancia(b)].sort((x, y) => x - y) as [number, number]
  return (maior + 0.05) / (menor + 0.05)
}

it('cada tema tem identificação própria', () => {
  expect(new Set(TEMAS.map((t) => t.id)).size).toBe(TEMAS.length)
})

describe.each(TEMAS)('tema $nome', (tema) => {
  it('tem texto legível', () => {
    const { fundo, painel, elevado, texto, suave, destaque, sobreDestaque } = tema.interface
    for (const superficie of [fundo, painel, elevado, tema.tabuleiro.escura.base]) {
      expect(contraste(texto, superficie)).toBeGreaterThan(4.5)
    }
    for (const superficie of [fundo, painel]) expect(contraste(suave, superficie)).toBeGreaterThan(4.5)
    expect(contraste(sobreDestaque, destaque)).toBeGreaterThan(4.5)
  })

  it('distingue as peças entre si e das casas', () => {
    const { w, b } = tema.pecas
    expect(contraste(w.plano.cor, b.plano.cor)).toBeGreaterThan(6)
    for (const { plano } of [w, b]) {
      for (const casa of [tema.tabuleiro.clara.base, tema.tabuleiro.escura.base]) {
        // Basta uma das duas cores da peça se destacar da casa.
        expect(Math.max(contraste(plano.cor, casa), contraste(plano.contorno, casa))).toBeGreaterThan(3)
      }
    }
  })

  it.each(Object.entries(tema.formas))('a peça %s cabe na casa e tem a altura declarada', (_, forma) => {
    const geometria = criarGeometria(forma)
    geometria.computeBoundingBox()
    const { min, max } = geometria.boundingBox!
    expect(Math.max(max.x, -min.x, max.z, -min.z)).toBeLessThan(0.47)
    expect(min.y).toBeCloseTo(0, 1)
    expect(Math.abs(max.y - forma.altura)).toBeLessThan(0.04)
    expect([...geometria.getAttribute('position').array].every(Number.isFinite)).toBe(true)
    expect([...geometria.getAttribute('normal').array].every(Number.isFinite)).toBe(true)
    expect(criarGeometriaDeClique(forma).getAttribute('position').count).toBeGreaterThan(0)
    expect(silhueta(forma)).not.toContain('NaN')
  })
})
