import { CanvasTexture, SRGBColorSpace } from 'three'
import type { Madeira, Tema } from '../temas/tema'

export const LADO_TABULEIRO = 9

/** Gerador pseudoaleatório com semente, para o tabuleiro sair sempre igual. */
function sorteador(semente: number) {
  return () => {
    semente = (semente + 0x6d2b79f5) | 0
    let t = Math.imul(semente ^ (semente >>> 15), 1 | semente)
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

/** Pinta casas, moldura e coordenadas numa única textura vista de cima (brancas embaixo). */
export function criarTexturaTabuleiro({ tabuleiro }: Tema): CanvasTexture {
  const tamanho = 2048
  const u = tamanho / LADO_TABULEIRO
  const borda = u / 2
  const tela = document.createElement('canvas')
  tela.width = tela.height = tamanho
  const ctx = tela.getContext('2d')!
  const sorteio = sorteador(7)

  function madeira({ base, veio }: Madeira, x: number, y: number, l: number, a: number) {
    ctx.save()
    ctx.beginPath()
    ctx.rect(x, y, l, a)
    ctx.clip()
    ctx.fillStyle = base
    ctx.fillRect(x, y, l, a)
    ctx.strokeStyle = veio
    const onda = 4 + sorteio() * 10
    const fase = sorteio() * 6
    for (let py = y - 20; py < y + a + 20; py += 3 + sorteio() * 9) {
      ctx.globalAlpha = 0.06 + sorteio() * 0.2
      ctx.lineWidth = 0.8 + sorteio() * 2.4
      ctx.beginPath()
      for (let px = 0; px <= l; px += l / 12) {
        ctx.lineTo(x + px, py + Math.sin((px / l) * 3 + fase) * onda)
      }
      ctx.stroke()
    }
    ctx.restore()
  }

  madeira(tabuleiro.moldura, 0, 0, tamanho, tamanho)
  for (let linha = 0; linha < 8; linha++) {
    for (let coluna = 0; coluna < 8; coluna++) {
      const cor = (linha + coluna) % 2 === 0 ? tabuleiro.clara : tabuleiro.escura
      madeira(cor, borda + coluna * u, borda + linha * u, u, u)
    }
  }
  ctx.strokeStyle = tabuleiro.letras
  ctx.lineWidth = 5
  ctx.strokeRect(borda - 5, borda - 5, 8 * u + 10, 8 * u + 10)

  ctx.fillStyle = tabuleiro.letras
  ctx.font = `600 ${u * 0.24}px "Figtree Variable", sans-serif`
  ctx.textAlign = 'center'
  ctx.textBaseline = 'middle'
  // Cada lado do tabuleiro recebe as coordenadas viradas para quem senta nele.
  for (const giro of [0, Math.PI]) {
    ctx.save()
    ctx.translate(tamanho / 2, tamanho / 2)
    ctx.rotate(giro)
    for (let i = 0; i < 8; i++) {
      const n = giro ? 7 - i : i
      ctx.fillText('abcdefgh'[n]!, (i - 3.5) * u, 4.25 * u)
      ctx.fillText(String(8 - n), -4.25 * u, (i - 3.5) * u)
    }
    ctx.restore()
  }

  const textura = new CanvasTexture(tela)
  textura.colorSpace = SRGBColorSpace
  textura.anisotropy = 8
  return textura
}
