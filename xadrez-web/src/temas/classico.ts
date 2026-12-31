import { FORMAS_STAUNTON } from './formas'
import type { Tema } from './tema'

/** Peças Staunton de madeira envernizada sobre feltro verde. */
export const classico: Tema = {
  id: 'classico',
  nome: 'Clássico',
  formas: FORMAS_STAUNTON,
  pecas: {
    w: {
      cor: '#e8c48c',
      rugosidade: 0.42,
      metal: 0,
      verniz: 0.55,
      plano: { cor: '#fff6e4', contorno: '#3b2114' },
    },
    b: {
      cor: '#3a1c12',
      rugosidade: 0.36,
      metal: 0,
      verniz: 0.7,
      plano: { cor: '#2a1510', contorno: '#e9cfa6' },
    },
  },
  tabuleiro: {
    acabamento: 'madeira',
    clara: { base: '#dcb67f', detalhe: '#a8763d' },
    escura: { base: '#7d4a2a', detalhe: '#4a2614' },
    moldura: { base: '#4b2617', detalhe: '#2a130b' },
    letras: '#e6c799',
  },
  cenario: { tipo: 'mesa', mesa: '#1d4a40' },
  interface: {
    fundo: '#15302b',
    painel: '#0e2420',
    elevado: '#1f443c',
    linha: '#2c5a50',
    texto: '#f3f7f4',
    suave: '#a9c4bb',
    destaque: '#2fd0a0',
    sobreDestaque: '#06241c',
  },
  marcas: { destino: '#2fd0a0', selecao: '#2fd0a0', ultimo: '#f4e06a', xeque: '#e8432e' },
  luz: { ambiente: 0.55, principal: 2.6, cor: '#fff1dc' },
  som: { tom: 190, onda: 'sine', cauda: 0.09, estalo: 0.8 },
}
