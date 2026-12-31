// Formato das mensagens de Xadrez.Servidor/Torneios.

export type FaseDoTorneio = 'agendado' | 'emAndamento' | 'encerrado'

export interface ResumoDoTorneio {
  id: number
  nome: string
  minutos: number
  incremento: number
  comecaEm: string
  terminaEm: string
  fase: FaseDoTorneio
  inscritos: number
}

export interface Classificado {
  nome: string
  pontos: number
  vitorias: number
  empates: number
  derrotas: number
  /** Partida em andamento, para assistir. */
  partida: string | null
}

export interface Torneio extends Omit<ResumoDoTorneio, 'inscritos'> {
  /** Até começar ou, se já começou, até acabar. */
  faltamMs: number
  /** Se eu recebo partidas; false também para quem saiu no meio. */
  inscrito: boolean
  minhaPartida: string | null
  classificacao: Classificado[]
}

/** Contagem em segundos inteiros; acima de um dia, só dias e horas. */
export function contagem(ms: number): string {
  const segundos = Math.ceil(Math.max(0, ms) / 1000)
  const horas = Math.floor(segundos / 3600)
  if (horas >= 24) return `${Math.floor(horas / 24)} d ${horas % 24} h`
  const mmss = [Math.floor((segundos % 3600) / 60), segundos % 60].map((n) => String(n).padStart(2, '0')).join(':')
  return horas ? `${horas}:${mmss}` : mmss
}

export const dataEHora = (texto: string) =>
  new Date(texto).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })

export const duracaoEmMinutos = ({ comecaEm, terminaEm }: { comecaEm: string; terminaEm: string }) =>
  Math.round((Date.parse(terminaEm) - Date.parse(comecaEm)) / 60_000)

/** O que ocupa o pódio: só quem pontuou. */
export const podio = (classificacao: Classificado[]) => classificacao.slice(0, 3).filter((c) => c.pontos > 0)
