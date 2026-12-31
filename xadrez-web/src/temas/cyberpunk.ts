import type { Forma, Ponto } from './formas'
import type { Tema } from './tema'

// Máquinas de blocos encaixados, com anéis de luz em volta.

const FACETAS = 6

/** Chassi com um vão no meio. Termina em [raio * 0.55, 0.22]. */
const chassi = (raio: number): Ponto[] => [
  [0, 0],
  [raio, 0],
  [raio, 0.08],
  [raio * 0.8, 0.08],
  [raio * 0.8, 0.13],
  [raio * 0.92, 0.13],
  [raio * 0.92, 0.19],
  [raio * 0.55, 0.22],
]

/** Drone de vigia. */
const peao: Forma = {
  facetas: FACETAS,
  altura: 0.78,
  perfil: [...chassi(0.3), [0.09, 0.3], [0.09, 0.42], [0.2, 0.48], [0.2, 0.68], [0.12, 0.78], [0, 0.78]],
  aneis: [{ raio: 0.26, espessura: 0.018, y: 0.58, inclinacao: 0 }],
}

/** Servidor blindado. */
const torre: Forma = {
  facetas: FACETAS,
  altura: 0.98,
  perfil: [...chassi(0.35), [0.17, 0.3], [0.17, 0.62], [0.28, 0.68], [0.28, 0.86], [0.18, 0.86], [0.18, 0.8], [0, 0.8]],
  ameias: { raio: 0.28, espessura: 0.09, base: 0.86, altura: 0.12, quantidade: 3 },
  aneis: [{ raio: 0.24, espessura: 0.02, y: 0.46, inclinacao: 0 }],
}

/** Cavalo robô, em blocos. */
const cavalo: Forma = {
  facetas: FACETAS,
  altura: 1.14,
  perfil: [...chassi(0.35), [0, 0.22]],
  contorno: [
    [-0.16, 0.17],
    [-0.3, 0.3],
    [-0.3, 0.64],
    [-0.21, 0.7],
    [-0.21, 0.95],
    [-0.11, 1.01],
    [-0.07, 1.14],
    [0.02, 1.0],
    [0.2, 0.92],
    [0.37, 0.75],
    [0.37, 0.58],
    [0.21, 0.58],
    [0.15, 0.66],
    [0.02, 0.6],
    [0.02, 0.46],
    [0.19, 0.34],
    [0.19, 0.17],
  ],
}

/** Antena. */
const bispo: Forma = {
  facetas: FACETAS,
  altura: 1.22,
  perfil: [...chassi(0.33), [0.09, 0.3], [0.09, 0.58], [0.19, 0.63], [0.19, 0.69], [0.09, 0.74], [0.17, 0.9], [0.07, 1.1], [0, 1.22]],
  aneis: [{ raio: 0.24, espessura: 0.018, y: 0.9, inclinacao: 0.3 }],
}

const dama: Forma = {
  facetas: FACETAS,
  altura: 1.36,
  perfil: [
    ...chassi(0.38),
    [0.16, 0.3],
    [0.1, 0.7],
    [0.22, 0.78],
    [0.22, 0.84],
    [0.11, 0.88],
    [0.24, 1.14],
    [0.24, 1.22],
    [0.1, 1.22],
    [0, 1.3],
  ],
  pontas: { raio: 0.04, distancia: 0.18, y: 1.2, altura: 0.16, quantidade: 6 },
  aneis: [{ raio: 0.31, espessura: 0.02, y: 1.0, inclinacao: 0.28 }],
}

const rei: Forma = {
  facetas: FACETAS,
  altura: 1.6,
  perfil: [
    ...chassi(0.39),
    [0.18, 0.3],
    [0.12, 0.8],
    [0.25, 0.88],
    [0.25, 0.96],
    [0.13, 1.0],
    [0.21, 1.18],
    [0.21, 1.27],
    [0, 1.34],
  ],
  cruz: { base: 1.3, altura: 0.3, largura: 0.25, espessura: 0.06 },
  aneis: [
    { raio: 0.24, espessura: 0.018, y: 0.5, inclinacao: 0 },
    { raio: 0.24, espessura: 0.018, y: 0.64, inclinacao: 0 },
  ],
}

/** Neon ciano contra neon magenta, no alto de um prédio. */
export const cyberpunk: Tema = {
  id: 'cyberpunk',
  nome: 'Cyberpunk',
  formas: { p: peao, r: torre, n: cavalo, b: bispo, q: dama, k: rei },
  pecas: {
    w: {
      cor: '#c4f8ff',
      rugosidade: 0.25,
      metal: 0.5,
      verniz: 0.6,
      brilho: { cor: '#00d5ff', intensidade: 0.28 },
      plano: { cor: '#e6feff', contorno: '#0b2a3a' },
    },
    b: {
      cor: '#7d1158',
      rugosidade: 0.25,
      metal: 0.5,
      verniz: 0.6,
      brilho: { cor: '#ff1f8f', intensidade: 0.3 },
      plano: { cor: '#4f0633', contorno: '#ffa6d6' },
    },
  },
  tabuleiro: {
    acabamento: 'circuito',
    clara: { base: '#7a72a8', detalhe: '#7df6ff' },
    escura: { base: '#26163f', detalhe: '#ff4fa6' },
    moldura: { base: '#12081f', detalhe: '#ff2e97' },
    letras: '#5cf3ff',
  },
  cenario: { tipo: 'cidade', mesa: '#1b1030' },
  interface: {
    fundo: '#14091f',
    painel: '#1e1030',
    elevado: '#37205a',
    linha: '#54348a',
    texto: '#fbf4ff',
    suave: '#c3b0e0',
    destaque: '#ffe14d',
    sobreDestaque: '#241c00',
  },
  marcas: { destino: '#ffe14d', selecao: '#ffe14d', ultimo: '#46f0a0', xeque: '#ff4b2b' },
  luz: { ambiente: 0.6, principal: 2.3, cor: '#e9dcff' },
  som: { tom: 330, onda: 'square', cauda: 0.07, estalo: 0.35 },
}
