import type { TipoPeca } from '../jogo/partida'

// Contornos das peças em unidades de casa (1 = lado de uma casa). A cena 3D gira ou extruda
// estes contornos e o tabuleiro 2D desenha a silhueta deles, então as duas visões combinam.

export type Ponto = readonly [x: number, y: number]

export interface Forma {
  /** Metade direita da peça, da base ao topo, girada em torno do eixo vertical. */
  perfil: Ponto[]
  altura: number
  /**
   * Número de faces planas em volta da peça; sem isto, ela é lisa. Com 4, ela fica alinhada às
   * casas, e o perfil mede as quinas.
   */
  facetas?: number
  /** Contorno lateral fechado, extrudado sobre a base (cabeça do cavalo). */
  contorno?: Ponto[]
  /** Dentes no alto da torre. */
  ameias?: { raio: number; espessura: number; base: number; altura: number; quantidade: number }
  /** Bolinhas da coroa da dama. */
  perolas?: { raio: number; distancia: number; y: number; quantidade: number }
  /** Pontas agudas em volta da coroa. */
  pontas?: { raio: number; distancia: number; y: number; altura: number; quantidade: number }
  cruz?: { base: number; altura: number; largura: number; espessura: number }
  /** Anéis em órbita da peça, com inclinação em radianos. */
  aneis?: { raio: number; espessura: number; y: number; inclinacao: number }[]
}

/** Curva quadrática de a até b puxada por c, sem repetir o ponto inicial. */
export function curva(a: Ponto, c: Ponto, b: Ponto, passos = 8): Ponto[] {
  return Array.from({ length: passos }, (_, i) => {
    const t = (i + 1) / passos
    const em = (k: 0 | 1) => (1 - t) ** 2 * a[k] + 2 * t * (1 - t) * c[k] + t ** 2 * b[k]
    return [em(0), em(1)] as const
  })
}

/** Arco de esfera centrado no eixo, do ângulo inicial (graus) até o topo. */
export function esfera(y: number, raio: number, inicio: number, passos = 12): Ponto[] {
  return Array.from({ length: passos + 1 }, (_, i) => {
    const angulo = ((inicio + ((90 - inicio) * i) / passos) * Math.PI) / 180
    return [Math.max(0, Math.cos(angulo) * raio), y + Math.sin(angulo) * raio] as const
  })
}

/** Pé torneado comum a todas as peças. Termina em [raio * 0.62, 0.21]. */
function pe(raio: number): Ponto[] {
  return [
    [0, 0],
    [raio, 0],
    ...curva([raio, 0], [raio * 1.05, 0.05], [raio, 0.09], 5),
    [raio * 0.9, 0.1],
    ...curva([raio * 0.9, 0.1], [raio * 0.92, 0.17], [raio * 0.7, 0.18], 5),
    [raio * 0.62, 0.21],
  ]
}

/** Anel saliente (colarinho) na altura y. */
function anel(y: number, dentro: number, fora: number, espessura = 0.05): Ponto[] {
  return [[dentro, y], ...curva([dentro, y], [fora * 1.12, y + espessura / 2], [dentro, y + espessura], 6)]
}

const peao: Forma = {
  altura: 0.82,
  perfil: [
    ...pe(0.3),
    ...curva([0.186, 0.21], [0.1, 0.3], [0.085, 0.5]),
    ...anel(0.5, 0.085, 0.19),
    ...esfera(0.67, 0.15, -55),
  ],
}

const torre: Forma = {
  altura: 0.96,
  perfil: [
    ...pe(0.34),
    ...curva([0.21, 0.21], [0.16, 0.32], [0.165, 0.62]),
    ...curva([0.165, 0.62], [0.17, 0.69], [0.26, 0.71], 6),
    [0.26, 0.84],
    [0.18, 0.84],
    [0.18, 0.78],
    [0, 0.78],
  ],
  ameias: { raio: 0.26, espessura: 0.08, base: 0.84, altura: 0.12, quantidade: 6 },
}

const cavalo: Forma = {
  altura: 1.1,
  perfil: [...pe(0.34), ...curva([0.21, 0.21], [0.23, 0.27], [0.2, 0.3], 5), [0, 0.3]],
  contorno: [
    [-0.2, 0.26],
    ...curva([-0.2, 0.26], [-0.33, 0.62], [-0.13, 0.95], 10),
    ...curva([-0.13, 0.95], [-0.08, 1.02], [-0.03, 1.1], 4),
    ...curva([-0.03, 1.1], [0.05, 1.05], [0.06, 0.97], 4),
    ...curva([0.06, 0.97], [0.17, 0.9], [0.22, 0.78], 6),
    ...curva([0.22, 0.78], [0.28, 0.7], [0.33, 0.66], 4),
    ...curva([0.33, 0.66], [0.38, 0.58], [0.3, 0.53], 5),
    ...curva([0.3, 0.53], [0.25, 0.5], [0.2, 0.56], 4),
    ...curva([0.2, 0.56], [0.12, 0.62], [0.05, 0.59], 5),
    ...curva([0.05, 0.59], [0.09, 0.5], [0.17, 0.42], 5),
    ...curva([0.17, 0.42], [0.22, 0.35], [0.2, 0.26], 5),
  ],
}

const bispo: Forma = {
  altura: 1.2,
  perfil: [
    ...pe(0.33),
    ...curva([0.205, 0.21], [0.09, 0.34], [0.085, 0.66]),
    ...anel(0.66, 0.085, 0.2),
    ...anel(0.72, 0.085, 0.15, 0.04),
    ...curva([0.085, 0.76], [0.25, 0.88], [0.05, 1.09], 14),
    ...esfera(1.145, 0.055, -60),
  ],
}

const dama: Forma = {
  altura: 1.4,
  perfil: [
    ...pe(0.37),
    ...curva([0.229, 0.21], [0.1, 0.36], [0.1, 0.8]),
    ...anel(0.8, 0.1, 0.23),
    ...anel(0.87, 0.1, 0.17, 0.04),
    ...curva([0.1, 0.91], [0.12, 1.1], [0.225, 1.24], 8),
    [0.19, 1.25],
    ...curva([0.19, 1.25], [0.13, 1.3], [0.05, 1.31], 5),
    ...esfera(1.345, 0.055, -40),
  ],
  perolas: { raio: 0.036, distancia: 0.205, y: 1.255, quantidade: 9 },
}

const rei: Forma = {
  altura: 1.6,
  perfil: [
    ...pe(0.38),
    ...curva([0.236, 0.21], [0.11, 0.36], [0.115, 0.88]),
    ...anel(0.88, 0.115, 0.25),
    ...anel(0.95, 0.115, 0.18, 0.04),
    ...curva([0.115, 0.99], [0.13, 1.14], [0.205, 1.28], 8),
    ...curva([0.205, 1.28], [0.2, 1.34], [0.05, 1.38], 7),
    [0, 1.38],
  ],
  cruz: { base: 1.36, altura: 0.24, largura: 0.19, espessura: 0.06 },
}

export const FORMAS_STAUNTON: Record<TipoPeca, Forma> = { p: peao, r: torre, n: cavalo, b: bispo, q: dama, k: rei }

/** Desenho SVG da peça vista de lado, com y crescendo para cima. */
export function silhueta(forma: Forma): string {
  const poligono = (pontos: Ponto[]) =>
    `M${pontos.map(([x, y]) => `${x.toFixed(3)} ${y.toFixed(3)}`).join('L')}Z`
  const retangulo = (x: number, y: number, l: number, a: number) => `M${x} ${y}h${l}v${a}h${-l}z`
  const circulo = (x: number, y: number, r: number) =>
    `M${x - r} ${y}a${r} ${r} 0 1 0 ${2 * r} 0a${r} ${r} 0 1 0 ${-2 * r} 0z`

  // De frente, uma peça quadrada mostra a face, mais estreita que a distância entre as quinas.
  const largura = forma.facetas === 4 ? Math.SQRT1_2 : 1
  const direita = forma.perfil.map(([x, y]) => [x * largura, y] as const)
  const partes = [poligono([...direita, ...direita.map(([x, y]) => [-x, y] as const).reverse()])]
  if (forma.contorno) partes.push(poligono(forma.contorno))
  if (forma.ameias) {
    const { raio, base, altura } = forma.ameias
    const largura = raio * 0.46
    for (const x of [-raio, -largura / 2, raio - largura]) {
      partes.push(retangulo(x, base - 0.1, largura, altura + 0.1))
    }
  }
  if (forma.perolas) {
    const { raio, distancia, y } = forma.perolas
    for (const k of [-1, -0.5, 0.5, 1]) partes.push(circulo(k * distancia, y, raio * 1.2))
  }
  if (forma.pontas) {
    const { raio, distancia, y, altura } = forma.pontas
    for (const k of [-1, -0.5, 0.5, 1]) {
      const x = k * distancia
      partes.push(poligono([[x - raio, y], [x + raio, y], [x, y + altura]]))
    }
  }
  if (forma.cruz) {
    const { base, altura, largura, espessura } = forma.cruz
    partes.push(retangulo(-espessura / 2, base, espessura, altura))
    partes.push(retangulo(-largura / 2, base + altura * 0.45, largura, espessura))
  }
  for (const { raio, espessura, y, inclinacao } of forma.aneis ?? []) {
    const [cos, sen] = [Math.cos(inclinacao), Math.sin(inclinacao)]
    const canto = (u: number, v: number): Ponto => [u * raio * cos - v * espessura * sen, y + u * raio * sen + v * espessura * cos]
    partes.push(poligono([canto(-1, -1), canto(1, -1), canto(1, 1), canto(-1, 1)]))
  }
  return partes.join('')
}
