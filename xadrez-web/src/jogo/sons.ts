import type { Timbre } from '../temas/tema'
import type { Estado } from './partida'

// Os sons são gerados na hora: nada a baixar e nenhuma gravação de terceiros.

export type Som = 'lance' | 'captura' | 'xeque' | 'fim'

/** O que se ouve ao passar de uma situação para a seguinte. Voltar lances não faz barulho. */
export function somDaMudanca(antes: Estado, depois: Estado): Som | null {
  const avancou = depois.san.length === antes.san.length + 1
  if (depois.fim && !antes.fim && (avancou || depois.san.length === antes.san.length)) return 'fim'
  if (!avancou) return null
  if (depois.reiEmXeque) return 'xeque'
  const capturadas = (estado: Estado) => estado.pecas.filter((p) => p.capturada).length
  return capturadas(depois) > capturadas(antes) ? 'captura' : 'lance'
}

let contexto: AudioContext | undefined
let ruido: AudioBuffer | undefined

export function tocar(som: Som, timbre: Timbre) {
  // Antes do primeiro toque na página o navegador não deixa sair som, e ele ficaria para depois.
  if (!('AudioContext' in window) || navigator.userActivation?.hasBeenActive === false) return
  contexto ??= new AudioContext()
  if (contexto.state !== 'running') void contexto.resume().catch(() => undefined)
  const agora = contexto.currentTime + 0.01

  switch (som) {
    case 'lance':
      bater(contexto, agora, timbre, 1)
      break
    case 'captura':
      bater(contexto, agora, timbre, 1)
      bater(contexto, agora + 0.07, { ...timbre, tom: timbre.tom * 0.7 }, 1.2)
      break
    case 'xeque':
      bater(contexto, agora, timbre, 1)
      nota(contexto, agora + 0.06, 740, 'triangle', 0.22, 0.16)
      nota(contexto, agora + 0.17, 988, 'triangle', 0.3, 0.16)
      break
    case 'fim':
      bater(contexto, agora, timbre, 1)
      for (const [i, hertz] of [392, 523, 659].entries()) nota(contexto, agora + 0.25 + i * 0.13, hertz, 'triangle', 0.7, 0.13)
  }
}

function bater(ctx: AudioContext, quando: number, { tom, onda, cauda, estalo }: Timbre, forca: number) {
  nota(ctx, quando, tom, onda, cauda, (onda === 'square' ? 0.12 : 0.4) * forca)
  const fonte = new AudioBufferSourceNode(ctx, { buffer: (ruido ??= criarRuido(ctx)) })
  const filtro = new BiquadFilterNode(ctx, { type: 'bandpass', frequency: Math.min(6000, tom * 8), Q: 0.8 })
  fonte.connect(filtro).connect(sumir(ctx, quando, 0.03, 0.35 * estalo * forca))
  fonte.start(quando)
  fonte.stop(quando + 0.05)
}

function nota(ctx: AudioContext, quando: number, hertz: number, onda: OscillatorType, duracao: number, volume: number) {
  const oscilador = new OscillatorNode(ctx, { type: onda, frequency: hertz })
  oscilador.connect(sumir(ctx, quando, duracao, volume))
  oscilador.start(quando)
  oscilador.stop(quando + duracao + 0.05)
}

/** Volume que começa cheio e cai até o silêncio. */
function sumir(ctx: AudioContext, quando: number, duracao: number, volume: number): GainNode {
  const ganho = new GainNode(ctx, { gain: 0 })
  ganho.gain.setValueAtTime(0, quando)
  ganho.gain.linearRampToValueAtTime(volume, quando + 0.003)
  ganho.gain.exponentialRampToValueAtTime(0.0001, quando + 0.003 + duracao)
  ganho.connect(ctx.destination)
  return ganho
}

function criarRuido(ctx: AudioContext): AudioBuffer {
  const amostras = Float32Array.from({ length: ctx.sampleRate * 0.05 }, () => Math.random() * 2 - 1)
  const buffer = ctx.createBuffer(1, amostras.length, ctx.sampleRate)
  buffer.copyToChannel(amostras, 0)
  return buffer
}
