import { Chess } from 'chess.js'
import type { Cor } from './partida'

/** Problema como vem do servidor (ProblemasEndpoints.cs). */
export interface Problema {
  id: string
  /** Posição antes do primeiro lance, que é do adversário. */
  fen: string
  /** Sequência certa, em UCI. */
  lances: string[]
  valor: number
  temas: string[]
}

/** Quem resolve joga depois do lance que abre o problema. */
export const corDeQuemResolve = (problema: Problema): Cor => (problema.fen.split(' ')[1] === 'w' ? 'b' : 'w')

export function julgar(problema: Problema, feitos: string[], lance: string): 'certo' | 'resolvido' | 'errado' {
  if (lance === problema.lances[feitos.length]) {
    return feitos.length === problema.lances.length - 1 ? 'resolvido' : 'certo'
  }
  // Só o mate pode ter mais de uma resposta certa: qualquer um termina a partida.
  const jogo = new Chess(problema.fen)
  for (const feito of [...feitos, lance]) jogo.move(feito)
  return jogo.isCheckmate() ? 'resolvido' : 'errado'
}

/** Solução em notação, sem o lance que abre o problema. */
export function solucaoEmSan(problema: Problema): string[] {
  const jogo = new Chess(problema.fen)
  return problema.lances.map((lance) => jogo.move(lance).san).slice(1)
}

// Os demais temas do Lichess (tamanho, fase da partida, origem) não ajudam quem está aprendendo.
const TEMAS: Record<string, string> = {
  mateIn1: 'mate em 1',
  mateIn2: 'mate em 2',
  mateIn3: 'mate em 3',
  mateIn4: 'mate em 4',
  mateIn5: 'mate em 5 ou mais',
  fork: 'garfo',
  pin: 'cravada',
  skewer: 'espeto',
  sacrifice: 'sacrifício',
  discoveredAttack: 'ataque descoberto',
  discoveredCheck: 'xeque descoberto',
  doubleCheck: 'xeque duplo',
  deflection: 'desvio',
  attraction: 'atração',
  clearance: 'abertura de espaço',
  interference: 'interferência',
  intermezzo: 'lance intermediário',
  xRayAttack: 'raio X',
  hangingPiece: 'peça desprotegida',
  trappedPiece: 'peça presa',
  capturingDefender: 'captura do defensor',
  exposedKing: 'rei exposto',
  attackingF2F7: 'ataque a f2 ou f7',
  kingsideAttack: 'ataque na ala do rei',
  queensideAttack: 'ataque na ala da dama',
  advancedPawn: 'peão avançado',
  promotion: 'promoção',
  underPromotion: 'subpromoção',
  enPassant: 'en passant',
  castling: 'roque',
  quietMove: 'lance quieto',
  defensiveMove: 'lance de defesa',
  zugzwang: 'zugzwang',
  backRankMate: 'mate do corredor',
  smotheredMate: 'mate sufocado',
  pawnEndgame: 'final de peões',
  knightEndgame: 'final de cavalos',
  bishopEndgame: 'final de bispos',
  rookEndgame: 'final de torres',
  queenEndgame: 'final de damas',
  queenRookEndgame: 'final de damas e torres',
}

export const temasEmPortugues = ({ temas }: Problema) => temas.flatMap((tema) => TEMAS[tema] ?? [])
