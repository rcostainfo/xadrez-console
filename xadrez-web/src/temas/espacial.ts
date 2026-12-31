import { curva, esfera, type Forma, type Ponto } from './formas'
import type { Tema } from './tema'

// Peças metálicas com partes que flutuam: onde o perfil toca o eixo (x = 0), a peça se interrompe.

/** Plataforma de lançamento. Termina no eixo. */
const plataforma = (raio: number): Ponto[] => [
  [0, 0],
  [raio * 0.8, 0],
  [raio, 0.05],
  [raio, 0.09],
  [raio * 0.72, 0.14],
  [raio * 0.4, 0.15],
  [0, 0.15],
]

/** Satélite: esfera flutuando sobre a plataforma. */
const peao: Forma = {
  altura: 0.7,
  perfil: [...plataforma(0.3), [0, 0.24], ...esfera(0.46, 0.2, -89)],
  aneis: [{ raio: 0.27, espessura: 0.022, y: 0.46, inclinacao: 0.35 }],
}

/** Estação orbital. */
const torre: Forma = {
  altura: 1.0,
  perfil: [
    ...plataforma(0.34),
    [0.15, 0.15],
    [0.12, 0.3],
    [0.12, 0.58],
    [0.28, 0.68],
    [0.28, 0.84],
    [0.18, 0.84],
    [0.18, 0.76],
    [0, 0.76],
  ],
  ameias: { raio: 0.28, espessura: 0.07, base: 0.84, altura: 0.16, quantidade: 3 },
  aneis: [{ raio: 0.24, espessura: 0.03, y: 0.42, inclinacao: 0 }],
}

/** Cavalo mecânico, em chapas angulosas. */
const cavalo: Forma = {
  altura: 1.14,
  perfil: plataforma(0.35),
  contorno: [
    [-0.12, 0.13],
    [-0.3, 0.46],
    [-0.27, 0.78],
    [-0.16, 0.94],
    [-0.2, 1.14],
    [0.03, 0.99],
    [0.17, 0.93],
    [0.37, 0.7],
    [0.36, 0.6],
    [0.12, 0.62],
    [0.0, 0.56],
    [0.05, 0.42],
    [0.2, 0.28],
    [0.17, 0.13],
  ],
}

/** Foguete pronto para partir. */
const bispo: Forma = {
  altura: 1.26,
  perfil: [
    ...plataforma(0.33),
    [0, 0.22],
    [0.09, 0.22],
    [0.12, 0.3],
    ...curva([0.12, 0.3], [0.27, 0.66], [0.13, 0.98], 12),
    ...curva([0.13, 0.98], [0.08, 1.1], [0, 1.26], 6),
  ],
  aneis: [{ raio: 0.2, espessura: 0.03, y: 0.66, inclinacao: 0 }],
}

/** Planeta com anel e luas. */
const dama: Forma = {
  altura: 1.36,
  perfil: [
    ...plataforma(0.37),
    [0.17, 0.15],
    ...curva([0.17, 0.15], [0.05, 0.3], [0.05, 0.62]),
    [0.13, 0.72],
    [0, 0.74],
    [0, 0.8],
    ...esfera(1.02, 0.22, -89, 18),
    [0, 1.27],
    ...esfera(1.31, 0.05, -89, 8),
  ],
  aneis: [{ raio: 0.35, espessura: 0.03, y: 1.02, inclinacao: 0.38 }],
}

/** Cruzador imperial: coroa aberta e estrela no topo. */
const rei: Forma = {
  altura: 1.6,
  perfil: [
    ...plataforma(0.38),
    [0.2, 0.15],
    ...curva([0.2, 0.15], [0.07, 0.35], [0.09, 0.82]),
    [0.25, 0.94],
    [0.25, 1.0],
    [0.1, 1.04],
    ...curva([0.1, 1.04], [0.12, 1.16], [0.22, 1.26], 6),
    [0.12, 1.27],
    [0, 1.31],
  ],
  cruz: { base: 1.34, altura: 0.26, largura: 0.24, espessura: 0.055 },
  aneis: [
    { raio: 0.2, espessura: 0.025, y: 0.5, inclinacao: 0 },
    { raio: 0.2, espessura: 0.025, y: 0.66, inclinacao: 0 },
  ],
}

/** Titânio contra plasma, num tabuleiro à deriva. */
export const espacial: Tema = {
  id: 'espacial',
  nome: 'Espacial',
  formas: { p: peao, r: torre, n: cavalo, b: bispo, q: dama, k: rei },
  pecas: {
    w: {
      cor: '#e6ecff',
      rugosidade: 0.28,
      metal: 0.55,
      verniz: 0.4,
      brilho: { cor: '#7fa8ff', intensidade: 0.12 },
      plano: { cor: '#f2f5ff', contorno: '#141b45' },
    },
    b: {
      cor: '#a3123f',
      rugosidade: 0.3,
      metal: 0.5,
      verniz: 0.4,
      brilho: { cor: '#ff2a5c', intensidade: 0.1 },
      plano: { cor: '#8a0f38', contorno: '#ffc2d0' },
    },
  },
  tabuleiro: {
    acabamento: 'painel',
    clara: { base: '#8794c9', detalhe: '#c4d0ff' },
    escura: { base: '#2a3369', detalhe: '#5c74d6' },
    moldura: { base: '#141a3d', detalhe: '#5c74d6' },
    letras: '#8fe3ff',
  },
  cenario: { tipo: 'espaco', mesa: '#3d4fa8' },
  interface: {
    fundo: '#0a0e26',
    painel: '#10163a',
    elevado: '#232c63',
    linha: '#36428a',
    texto: '#f1f4ff',
    suave: '#aeb9e8',
    destaque: '#6fdcff',
    sobreDestaque: '#04202c',
  },
  marcas: { destino: '#3df0b5', selecao: '#3df0b5', ultimo: '#ffd45e', xeque: '#ff6a2b' },
  luz: { ambiente: 0.6, principal: 2.8, cor: '#e8eeff' },
  som: { tom: 520, onda: 'sine', cauda: 0.28, estalo: 0.25 },
}
