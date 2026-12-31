import { CanvasTexture, SRGBColorSpace } from 'three'
import type { Superficie, Tema } from '../temas/tema'
import { sorteador } from './sorteio'

export const LADO_TABULEIRO = 9

/** Pinta casas, moldura e coordenadas numa única textura vista de cima (brancas embaixo). */
export function criarTexturaTabuleiro({ tabuleiro }: Tema): CanvasTexture {
  const tamanho = 2048
  const u = tamanho / LADO_TABULEIRO
  const borda = u / 2
  const tela = document.createElement('canvas')
  tela.width = tela.height = tamanho
  const ctx = tela.getContext('2d')!
  const sorteio = sorteador(7)

  function pintar({ base, detalhe }: Superficie, x: number, y: number, l: number, a: number) {
    ctx.save()
    ctx.beginPath()
    ctx.rect(x, y, l, a)
    ctx.clip()
    ctx.fillStyle = base
    ctx.fillRect(x, y, l, a)
    ctx.strokeStyle = ctx.fillStyle = detalhe
    ACABAMENTOS[tabuleiro.acabamento](ctx, sorteio, x, y, l, a)
    ctx.restore()
  }

  pintar(tabuleiro.moldura, 0, 0, tamanho, tamanho)
  for (let linha = 0; linha < 8; linha++) {
    for (let coluna = 0; coluna < 8; coluna++) {
      const cor = (linha + coluna) % 2 === 0 ? tabuleiro.clara : tabuleiro.escura
      pintar(cor, borda + coluna * u, borda + linha * u, u, u)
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

type Acabamento = (
  ctx: CanvasRenderingContext2D,
  sorteio: () => number,
  x: number,
  y: number,
  l: number,
  a: number,
) => void

/** Detalhes desenhados sobre a cor de base, já recortados na área da casa. */
const ACABAMENTOS: Record<Tema['tabuleiro']['acabamento'], Acabamento> = {
  madeira(ctx, sorteio, x, y, l, a) {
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
  },

  pedra(ctx, sorteio, x, y, l, a) {
    for (let i = 0; i < (l * a) / 90; i++) {
      ctx.globalAlpha = 0.05 + sorteio() * 0.16
      const raio = 0.8 + sorteio() ** 3 * 7
      ctx.beginPath()
      ctx.ellipse(x + sorteio() * l, y + sorteio() * a, raio, raio * 0.7, sorteio() * 3, 0, Math.PI * 2)
      ctx.fill()
    }
    // Uma rachadura e o rejunte em volta da laje.
    ctx.globalAlpha = 0.4
    ctx.lineWidth = 1.6
    ctx.beginPath()
    let [px, py] = [x + sorteio() * l, y]
    for (let i = 0; i < 7; i++) {
      ctx.lineTo(px, py)
      px += (sorteio() - 0.5) * 50
      py += sorteio() * 30
    }
    ctx.stroke()
    ctx.globalAlpha = 0.75
    ctx.lineWidth = 7
    ctx.strokeRect(x, y, l, a)
  },

  painel(ctx, _sorteio, x, y, l, a) {
    const margem = 13
    ctx.globalAlpha = 0.55
    ctx.lineWidth = 2.5
    ctx.strokeRect(x + margem, y + margem, l - 2 * margem, a - 2 * margem)
    ctx.globalAlpha = 0.9
    ctx.lineWidth = 3
    ctx.strokeRect(x, y, l, a)
  },
}
