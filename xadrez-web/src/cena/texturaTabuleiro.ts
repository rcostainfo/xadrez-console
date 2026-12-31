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

  gelo(ctx, sorteio, x, y, l, a) {
    // Neve fina presa no gelo.
    for (let i = 0; i < 90; i++) {
      ctx.globalAlpha = 0.05 + sorteio() * 0.14
      ctx.beginPath()
      ctx.arc(x + sorteio() * l, y + sorteio() * a, 0.6 + sorteio() ** 2 * 6, 0, Math.PI * 2)
      ctx.fill()
    }
    // Trincas que saem da borda e se dividem.
    for (let i = 0; i < 2; i++) {
      let [px, py, rumo] = [x + sorteio() * l, y + (i ? a : 0), (i ? -1 : 1) * (0.9 + sorteio() * 1.3)]
      ctx.globalAlpha = 0.3 + sorteio() * 0.2
      for (let passo = 0; passo < 6; passo++) {
        ctx.lineWidth = 2.6 - passo * 0.35
        ctx.beginPath()
        ctx.moveTo(px, py)
        rumo += (sorteio() - 0.5) * 0.9
        px += Math.cos(rumo) * l * 0.13
        py += Math.sin(rumo) * a * 0.13
        ctx.lineTo(px, py)
        ctx.lineTo(px + Math.cos(rumo + 0.8) * l * 0.07, py + Math.sin(rumo + 0.8) * a * 0.07)
        ctx.stroke()
      }
    }
    ctx.globalAlpha = 0.5
    ctx.lineWidth = 4
    ctx.strokeRect(x, y, l, a)
  },

  circuito(ctx, sorteio, x, y, l, a) {
    // Trilhas que saem da borda, dobram uma vez e acabam num ponto de solda.
    ctx.lineWidth = 2.4
    for (let i = 0; i < 5; i++) {
      const [inicio, reto, desvio] = [l * (0.14 + i * 0.18), a * (0.08 + sorteio() * 0.16), (sorteio() - 0.5) * l * 0.16]
      const deBaixo = sorteio() < 0.5
      const em = (py: number) => (deBaixo ? y + a - py : y + py)
      const fim = reto + Math.abs(desvio) + a * 0.07
      ctx.globalAlpha = 0.28
      ctx.beginPath()
      ctx.moveTo(x + inicio, em(0))
      ctx.lineTo(x + inicio, em(reto))
      ctx.lineTo(x + inicio + desvio, em(reto + Math.abs(desvio)))
      ctx.lineTo(x + inicio + desvio, em(fim))
      ctx.stroke()
      ctx.globalAlpha = 0.45
      ctx.beginPath()
      ctx.arc(x + inicio + desvio, em(fim), 5, 0, Math.PI * 2)
      ctx.fill()
    }
    ctx.globalAlpha = 0.8
    ctx.lineWidth = 3
    ctx.strokeRect(x, y, l, a)
  },
}
