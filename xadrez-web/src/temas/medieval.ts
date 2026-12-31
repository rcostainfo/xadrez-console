import type { Forma, Ponto } from './formas'
import type { Tema } from './tema'

// Peças talhadas em pedra: poucas faces, planas, e quinas vivas.

const FACETAS = 8

/** Plinto em dois degraus. Termina em [raio * 0.7, 0.2]. */
const plinto = (raio: number): Ponto[] => [
  [0, 0],
  [raio, 0],
  [raio, 0.1],
  [raio * 0.84, 0.12],
  [raio * 0.84, 0.17],
  [raio * 0.7, 0.2],
]

/** Soldado com capacete de aba larga. */
const peao: Forma = {
  facetas: FACETAS,
  altura: 0.84,
  perfil: [
    ...plinto(0.31),
    [0.13, 0.46],
    [0.17, 0.5],
    [0.1, 0.53],
    [0.1, 0.58],
    [0.225, 0.6],
    [0.225, 0.635],
    [0.14, 0.67],
    [0.12, 0.76],
    [0, 0.84],
  ],
}

/** Torre de castelo com ameias largas. */
const torre: Forma = {
  facetas: FACETAS,
  altura: 1.02,
  perfil: [
    ...plinto(0.36),
    [0.21, 0.3],
    [0.2, 0.66],
    [0.29, 0.75],
    [0.29, 0.88],
    [0.2, 0.88],
    [0.2, 0.8],
    [0, 0.8],
  ],
  ameias: { raio: 0.29, espessura: 0.09, base: 0.88, altura: 0.14, quantidade: 4 },
}

/** Cavalo de guerra, em linhas retas. */
const cavalo: Forma = {
  facetas: FACETAS,
  altura: 1.14,
  perfil: [...plinto(0.35), [0.23, 0.3], [0, 0.3]],
  contorno: [
    [-0.22, 0.26],
    [-0.28, 0.55],
    [-0.22, 0.84],
    [-0.1, 0.99],
    [-0.08, 1.14],
    [0.02, 1.02],
    [0.12, 0.96],
    [0.36, 0.7],
    [0.33, 0.56],
    [0.22, 0.54],
    [0.06, 0.64],
    [0.1, 0.48],
    [0.22, 0.38],
    [0.22, 0.26],
  ],
}

/** Bispo de mitra pontuda. */
const bispo: Forma = {
  facetas: FACETAS,
  altura: 1.26,
  perfil: [
    ...plinto(0.33),
    [0.12, 0.6],
    [0.2, 0.65],
    [0.2, 0.69],
    [0.11, 0.72],
    [0.13, 0.78],
    [0.2, 0.9],
    [0.13, 1.06],
    [0, 1.2],
  ],
  cruz: { base: 1.12, altura: 0.14, largura: 0.1, espessura: 0.035 },
}

/** Rainha de vestido amplo e coroa de pontas finas. */
const dama: Forma = {
  facetas: FACETAS,
  altura: 1.38,
  perfil: [
    ...plinto(0.38),
    [0.22, 0.42],
    [0.1, 0.78],
    [0.2, 0.86],
    [0.2, 0.9],
    [0.09, 0.95],
    [0.14, 1.04],
    [0.24, 1.24],
    [0.19, 1.24],
    [0.13, 1.18],
    [0.08, 1.32],
    [0, 1.38],
  ],
  perolas: { raio: 0.042, distancia: 0.215, y: 1.27, quantidade: 8 },
}

/** Rei com coroa de ameias e cruz. */
const rei: Forma = {
  facetas: FACETAS,
  altura: 1.62,
  perfil: [
    ...plinto(0.4),
    [0.24, 0.5],
    [0.15, 0.88],
    [0.26, 0.95],
    [0.26, 1.0],
    [0.13, 1.05],
    [0.17, 1.12],
    [0.23, 1.24],
    [0.16, 1.24],
    [0.13, 1.34],
    [0, 1.4],
  ],
  ameias: { raio: 0.23, espessura: 0.06, base: 1.24, altura: 0.1, quantidade: 4 },
  cruz: { base: 1.36, altura: 0.26, largura: 0.2, espessura: 0.065 },
}

/** Calcário e basalto à luz de velas. */
export const medieval: Tema = {
  id: 'medieval',
  nome: 'Medieval',
  formas: { p: peao, r: torre, n: cavalo, b: bispo, q: dama, k: rei },
  pecas: {
    w: {
      cor: '#e9dcc0',
      rugosidade: 0.85,
      metal: 0,
      verniz: 0,
      plano: { cor: '#f4ead2', contorno: '#2e2320' },
    },
    b: {
      cor: '#55535f',
      rugosidade: 0.65,
      metal: 0.1,
      verniz: 0,
      plano: { cor: '#28252d', contorno: '#e2d3b2' },
    },
  },
  tabuleiro: {
    acabamento: 'pedra',
    clara: { base: '#c9bb9d', detalhe: '#8d7d62' },
    escura: { base: '#6c6058', detalhe: '#463c38' },
    moldura: { base: '#4a3f3c', detalhe: '#251d1c' },
    letras: '#e8c988',
  },
  cenario: { tipo: 'castelo', mesa: '#4a2a20' },
  interface: {
    fundo: '#321a1f',
    painel: '#211014',
    elevado: '#4d2a30',
    linha: '#6b3d44',
    texto: '#faf3e6',
    suave: '#d3b9ac',
    destaque: '#e9b44c',
    sobreDestaque: '#2b1605',
  },
  marcas: { destino: '#2f62c4', selecao: '#3f78e0', ultimo: '#f0b429', xeque: '#dc3522' },
  luz: { ambiente: 0.5, principal: 2.2, cor: '#ffd9a3' },
  som: { tom: 130, onda: 'sine', cauda: 0.07, estalo: 1 },
}
