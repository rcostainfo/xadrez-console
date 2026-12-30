import { calcularEstado, type Casa, type Cor, type Estado, type Fim, type Lance, type Promocao } from '../jogo/partida'

// Formato das mensagens do Xadrez.Servidor (EstadoPublico.cs e PartidasEndpoints.cs).

export type CorNoServidor = 'branca' | 'preta'
export type Status = 'aguardando' | 'emAndamento' | 'terminada' | 'cancelada'
export type Resultado = 'emAndamento' | 'vitoriaDasBrancas' | 'vitoriaDasPretas' | 'empate'

export interface Jogador {
  nome: string
  conectado: boolean
}

export interface EstadoPublico {
  id: string
  status: Status
  criador: string
  brancas: Jogador | null
  pretas: Jogador | null
  lances: string[]
  inicialMs: number
  incrementoMs: number
  brancasMs: number
  pretasMs: number
  relogioCorrendo: boolean
  prazoDoPrimeiroLanceMs: number | null
  ofertaDeEmpate: CorNoServidor | null
  podeOferecerEmpate: boolean
  resultado: Resultado
  motivo: string
}

export interface ResumoDaPartida {
  id: string
  status: Status
  minhaCor: CorNoServidor
  adversario: string | null
  inicialMs: number
  incrementoMs: number
  resultado: Resultado
  criadaEm: string
}

const MOTIVOS: Record<string, string> = {
  xequemate: 'xeque-mate',
  afogamento: 'afogamento',
  materialInsuficiente: 'material insuficiente',
  triplaRepeticao: 'tripla repetição',
  quintuplaRepeticao: 'quíntupla repetição',
  cinquentaLances: 'regra dos 50 lances',
  setentaECincoLances: 'regra dos 75 lances',
  desistencia: 'desistência',
  acordo: 'acordo',
  tempoEsgotado: 'tempo esgotado',
}

export const corLocal = (cor: CorNoServidor): Cor => (cor === 'branca' ? 'w' : 'b')

export const vencedorDe = (resultado: Resultado): Cor | null =>
  resultado === 'vitoriaDasBrancas' ? 'w' : resultado === 'vitoriaDasPretas' ? 'b' : null

export const jogadorDe = (partida: EstadoPublico, cor: Cor) => (cor === 'w' ? partida.brancas : partida.pretas)

export function minhaCorEm(partida: EstadoPublico, eu: string): Cor | null {
  if (partida.brancas?.nome === eu) return 'w'
  return partida.pretas?.nome === eu ? 'b' : null
}

export const lerLance = (texto: string): Lance => ({
  origem: texto.slice(0, 2) as Casa,
  destino: texto.slice(2, 4) as Casa,
  ...(texto[4] && { promocao: texto[4] as Promocao }),
})

export const escreverLance = ({ origem, destino, promocao }: Lance) => origem + destino + (promocao ?? '')

export const descreverRitmo = ({ inicialMs, incrementoMs }: { inicialMs: number; incrementoMs: number }) =>
  `${inicialMs / 60_000}+${incrementoMs / 1000}`

/**
 * Tabuleiro a mostrar: os lances do servidor mais, se houver, o que acabei de jogar e ainda não
 * foi confirmado. O fim da partida vem sempre do servidor, que conhece o relógio e os acordos.
 */
export function montarEstado(partida: EstadoPublico, pendente: string | null): Estado {
  const lances = pendente ? [...partida.lances, pendente] : partida.lances
  const estado = calcularEstado({ lances: lances.map(lerLance), encerramento: null })
  if (partida.status === 'emAndamento') return { ...estado, fim: null }

  const fim: Fim = {
    vencedor: vencedorDe(partida.resultado),
    motivo: MOTIVOS[partida.motivo] ?? 'cancelamento',
  }
  return { ...estado, fim, destinos: new Map(), podeReivindicarEmpate: false }
}

/** Quem está com o relógio andando, ou null se ele está parado. */
export function relogioDe(partida: EstadoPublico): Cor | null {
  if (!partida.relogioCorrendo) return null
  return partida.lances.length % 2 === 0 ? 'w' : 'b'
}

export function formatarTempo(ms: number): string {
  const restante = Math.max(0, ms)
  if (restante < 20_000) {
    const decimos = Math.floor(restante / 100)
    return `0:${String(Math.floor(decimos / 10)).padStart(2, '0')}.${decimos % 10}`
  }
  const segundos = Math.ceil(restante / 1000)
  const horas = Math.floor(segundos / 3600)
  const minutos = Math.floor((segundos % 3600) / 60)
  const ss = String(segundos % 60).padStart(2, '0')
  return horas ? `${horas}:${String(minutos).padStart(2, '0')}:${ss}` : `${minutos}:${ss}`
}
