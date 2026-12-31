import { curva, esfera, type Forma, type Ponto } from './formas'
import type { Tema } from './tema'

// Vasos, obeliscos e colunas: metade das peças é redonda e metade é quadrada, como nos templos.

const PEDRA_QUADRADA = 4

/** Base redonda de coluna. Termina em [raio * 0.76, 0.1]. */
const base = (raio: number): Ponto[] => [
  [0, 0],
  [raio, 0],
  [raio, 0.07],
  [raio * 0.76, 0.1],
]

/** Vaso canópico com tampa em forma de cabeça. */
const peao: Forma = {
  altura: 0.81,
  perfil: [
    ...base(0.28),
    ...curva([0.213, 0.1], [0.31, 0.32], [0.19, 0.5]),
    [0.15, 0.52],
    [0.18, 0.55],
    ...esfera(0.66, 0.15, -40),
  ],
}

/** Pilone de templo, de paredes inclinadas. */
const torre: Forma = {
  facetas: PEDRA_QUADRADA,
  altura: 0.98,
  perfil: [
    [0, 0],
    [0.45, 0],
    [0.45, 0.1],
    [0.39, 0.12],
    [0.3, 0.68],
    [0.34, 0.7],
    [0.34, 0.74],
    [0.43, 0.84],
    [0.43, 0.9],
    [0.3, 0.9],
    [0.3, 0.98],
    [0, 0.98],
  ],
}

/** Anúbis, de orelhas em pé, no lugar do cavalo. */
const cavalo: Forma = {
  altura: 1.16,
  perfil: [...base(0.35), [0.25, 0.2], [0, 0.2]],
  contorno: [
    [-0.2, 0.16],
    [-0.24, 0.5],
    [-0.2, 0.76],
    [-0.22, 0.92],
    [-0.14, 1.16],
    [-0.04, 0.93],
    [0.04, 0.9],
    [0.17, 0.8],
    [0.36, 0.73],
    [0.37, 0.65],
    [0.14, 0.6],
    [0.05, 0.5],
    [0.09, 0.34],
    [0.2, 0.16],
  ],
}

const bispo: Forma = {
  facetas: PEDRA_QUADRADA,
  altura: 1.24,
  perfil: [
    [0, 0],
    [0.43, 0],
    [0.43, 0.09],
    [0.34, 0.11],
    [0.34, 0.19],
    [0.24, 0.21],
    [0.16, 1.04],
    [0, 1.24],
  ],
}

/** Coluna de lótus com o disco do Sol. */
const dama: Forma = {
  altura: 1.36,
  perfil: [
    ...base(0.37),
    ...curva([0.281, 0.1], [0.11, 0.2], [0.11, 0.7]),
    [0.17, 0.72],
    [0.17, 0.77],
    [0.11, 0.79],
    ...curva([0.11, 0.79], [0.13, 1.0], [0.28, 1.05]),
    [0.1, 1.06],
    ...esfera(1.2, 0.16, -58),
  ],
}

/** Faraó com a coroa alta do Alto Egito. */
const rei: Forma = {
  altura: 1.6,
  perfil: [
    ...base(0.39),
    ...curva([0.296, 0.1], [0.13, 0.2], [0.14, 0.8]),
    [0.25, 0.85],
    [0.25, 0.93],
    [0.17, 0.95],
    ...curva([0.17, 0.95], [0.32, 1.14], [0.07, 1.32], 12),
    ...esfera(1.36, 0.075, -40),
  ],
  cruz: { base: 1.38, altura: 0.22, largura: 0.17, espessura: 0.055 },
}

/** Ouro contra basalto, com casas de lápis-lazúli e areia. */
export const egito: Tema = {
  id: 'egito',
  nome: 'Egito',
  formas: { p: peao, r: torre, n: cavalo, b: bispo, q: dama, k: rei },
  pecas: {
    w: {
      cor: '#e9bd5c',
      rugosidade: 0.34,
      metal: 0.6,
      verniz: 0.2,
      plano: { cor: '#f9df9a', contorno: '#3a2607' },
    },
    b: {
      cor: '#2b2c36',
      rugosidade: 0.4,
      metal: 0.25,
      verniz: 0.35,
      plano: { cor: '#1b1c24', contorno: '#e9c25c' },
    },
  },
  tabuleiro: {
    acabamento: 'pedra',
    clara: { base: '#e2c793', detalhe: '#b08d52' },
    escura: { base: '#27507e', detalhe: '#173356' },
    moldura: { base: '#7a531d', detalhe: '#4b300c' },
    letras: '#fbe3a4',
  },
  cenario: { tipo: 'deserto', mesa: '#c08f4e' },
  interface: {
    fundo: '#2e2113',
    painel: '#1e150b',
    elevado: '#4a3820',
    linha: '#6a5230',
    texto: '#fbf3e0',
    suave: '#d6c19a',
    destaque: '#35c4b5',
    sobreDestaque: '#03211e',
  },
  marcas: { destino: '#12b886', selecao: '#1fd3a0', ultimo: '#ff9f43', xeque: '#e0362c' },
  luz: { ambiente: 0.5, principal: 2.9, cor: '#ffe2ad' },
  som: { tom: 105, onda: 'sine', cauda: 0.12, estalo: 0.9 },
}
