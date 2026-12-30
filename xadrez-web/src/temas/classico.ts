import { FORMAS_STAUNTON } from './formas'
import type { Tema } from './tema'

/** Peças Staunton de madeira envernizada sobre feltro verde. */
export const classico: Tema = {
  id: 'classico',
  nome: 'Clássico',
  formas: FORMAS_STAUNTON,
  pecas: {
    w: { cor: '#e8c48c', rugosidade: 0.42, metal: 0, verniz: 0.55 },
    b: { cor: '#3a1c12', rugosidade: 0.36, metal: 0, verniz: 0.7 },
  },
  tabuleiro: {
    clara: { base: '#dcb67f', veio: '#a8763d' },
    escura: { base: '#7d4a2a', veio: '#4a2614' },
    moldura: { base: '#4b2617', veio: '#2a130b' },
    letras: '#e6c799',
  },
  mesa: '#1d4a40',
  fundo: '#15302b',
  marcas: { destino: '#2fd0a0', selecao: '#2fd0a0', ultimo: '#f4e06a', xeque: '#e8432e' },
  luz: { ambiente: 0.55, principal: 2.6, cor: '#fff1dc' },
}
