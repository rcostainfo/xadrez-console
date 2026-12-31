import type { Forma, Ponto } from './formas'
import type { Tema } from './tema'

// Peças lapidadas em gelo: seis faces, como um floco, e pontas agudas.

const FACETAS = 6

/** Bloco de gelo. Termina em [raio * 0.5, 0.2]. */
const bloco = (raio: number): Ponto[] => [
  [0, 0],
  [raio * 0.86, 0],
  [raio, 0.07],
  [raio * 0.8, 0.16],
  [raio * 0.5, 0.2],
]

/** Cristal sobre uma haste fina. */
const peao: Forma = {
  facetas: FACETAS,
  altura: 0.82,
  perfil: [...bloco(0.3), [0.09, 0.34], [0.2, 0.52], [0.17, 0.66], [0, 0.82]],
}

/** Torre de geleira. */
const torre: Forma = {
  facetas: FACETAS,
  altura: 0.98,
  perfil: [...bloco(0.36), [0.2, 0.3], [0.18, 0.6], [0.29, 0.72], [0.29, 0.84], [0.18, 0.84], [0.18, 0.77], [0, 0.77]],
  ameias: { raio: 0.28, espessura: 0.1, base: 0.84, altura: 0.14, quantidade: 3 },
}

/** Cavalo de crina estilhaçada. */
const cavalo: Forma = {
  facetas: FACETAS,
  altura: 1.14,
  perfil: [...bloco(0.36), [0, 0.2]],
  contorno: [
    [-0.18, 0.15],
    [-0.33, 0.48],
    [-0.23, 0.58],
    [-0.31, 0.8],
    [-0.18, 0.86],
    [-0.16, 1.14],
    [-0.02, 1.0],
    [0.1, 0.96],
    [0.36, 0.68],
    [0.3, 0.55],
    [0.1, 0.62],
    [0.03, 0.52],
    [0.2, 0.3],
    [0.17, 0.15],
  ],
}

/** Lasca comprida. */
const bispo: Forma = {
  facetas: FACETAS,
  altura: 1.24,
  perfil: [...bloco(0.33), [0.08, 0.4], [0.18, 0.46], [0.08, 0.53], [0.2, 0.76], [0.13, 1.02], [0, 1.24]],
}

/** Coroa de estalagmites. */
const dama: Forma = {
  facetas: FACETAS,
  altura: 1.38,
  perfil: [...bloco(0.38), [0.12, 0.5], [0.1, 0.74], [0.2, 0.84], [0.25, 1.0], [0.15, 1.04], [0, 1.2]],
  pontas: { raio: 0.065, distancia: 0.18, y: 0.98, altura: 0.4, quantidade: 6 },
}

const rei: Forma = {
  facetas: FACETAS,
  altura: 1.6,
  perfil: [...bloco(0.39), [0.15, 0.5], [0.12, 0.86], [0.24, 0.96], [0.24, 1.08], [0.12, 1.14], [0.1, 1.24], [0, 1.36]],
  pontas: { raio: 0.055, distancia: 0.18, y: 1.05, altura: 0.2, quantidade: 6 },
  cruz: { base: 1.3, altura: 0.3, largura: 0.24, espessura: 0.06 },
}

/** Gelo claro contra gelo profundo, num lago congelado. */
export const gelo: Tema = {
  id: 'gelo',
  nome: 'Gelo',
  formas: { p: peao, r: torre, n: cavalo, b: bispo, q: dama, k: rei },
  pecas: {
    w: {
      cor: '#eaf7ff',
      rugosidade: 0.12,
      metal: 0.05,
      verniz: 1,
      brilho: { cor: '#9fdcff', intensidade: 0.12 },
      plano: { cor: '#ffffff', contorno: '#12344a' },
    },
    b: {
      cor: '#0f4a78',
      rugosidade: 0.12,
      metal: 0.15,
      verniz: 1,
      brilho: { cor: '#0a5fa8', intensidade: 0.18 },
      plano: { cor: '#0b2c46', contorno: '#c9ecff' },
    },
  },
  tabuleiro: {
    acabamento: 'gelo',
    clara: { base: '#c6e0ee', detalhe: '#ffffff' },
    escura: { base: '#386d90', detalhe: '#a9dcf5' },
    moldura: { base: '#173f5a', detalhe: '#6fb4d6' },
    letras: '#d8f1ff',
  },
  cenario: { tipo: 'gelo', mesa: '#6f9fba' },
  interface: {
    fundo: '#123248',
    painel: '#0b2436',
    elevado: '#1f4a66',
    linha: '#2f6485',
    texto: '#f2faff',
    suave: '#a9cbe0',
    destaque: '#ffc46b',
    sobreDestaque: '#2b1a02',
  },
  marcas: { destino: '#ff9d2e', selecao: '#ffb13d', ultimo: '#ffe07a', xeque: '#f0392b' },
  luz: { ambiente: 0.6, principal: 2.4, cor: '#eaf6ff' },
  som: { tom: 1250, onda: 'triangle', cauda: 0.16, estalo: 0.45 },
}
