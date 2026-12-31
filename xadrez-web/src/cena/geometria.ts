import {
  BoxGeometry,
  ConeGeometry,
  ExtrudeGeometry,
  LatheGeometry,
  Shape,
  SphereGeometry,
  TorusGeometry,
  Vector2,
  type BufferGeometry,
} from 'three'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'
import type { Forma } from '../temas/formas'

/** O contorno do cavalo aponta para +x; quase de perfil ele fica reconhecível dos dois lados. */
export const GIRO_DA_PECA = Math.PI * 0.12

/**
 * Volume invisível que recebe o clique. Acompanha o contorno da peça, para não cobrir a casa
 * de trás, mas engrossa as partes finas, difíceis de acertar com o dedo.
 */
export function criarGeometriaDeClique(forma: Forma): BufferGeometry {
  const minimo = forma.contorno ? 0.22 : 0.11
  const pontos = forma.perfil
    .filter(([x]) => x > 0)
    .map(([x, y]) => new Vector2(Math.max(x, minimo), y))
  pontos.push(new Vector2(minimo, forma.altura), new Vector2(0, forma.altura))
  return new LatheGeometry(pontos, 12)
}

/** Junta todas as partes da peça em uma geometria só, para desenhá-la de uma vez. */
export function criarGeometria(forma: Forma): BufferGeometry {
  const corpo = new LatheGeometry(forma.perfil.map(([x, y]) => new Vector2(x, y)), forma.facetas ?? 40)
  // Desfaz o giro da peça, para as faces ficarem paralelas às casas.
  if (forma.facetas === 4) corpo.rotateY(Math.PI / 4 - GIRO_DA_PECA)
  const partes: BufferGeometry[] = [corpo]

  if (forma.contorno) {
    const espessura = 0.16
    const chanfro = 0.05
    const cabeca = new ExtrudeGeometry(new Shape(forma.contorno.map(([x, y]) => new Vector2(x, y))), {
      depth: espessura,
      bevelEnabled: true,
      bevelThickness: chanfro,
      bevelSize: 0.035,
      bevelOffset: -0.035,
      bevelSegments: 4,
    })
    partes.push(cabeca.translate(0, 0, -espessura / 2))
  }

  if (forma.ameias) {
    const { raio, espessura, base, altura, quantidade } = forma.ameias
    const passo = (Math.PI * 2) / quantidade
    for (let i = 0; i < quantidade; i++) {
      const inicio = i * passo
      const fim = inicio + passo * 0.62
      const arco = new Shape()
      arco.absarc(0, 0, raio, inicio, fim, false)
      arco.absarc(0, 0, raio - espessura, fim, inicio, true)
      const dente = new ExtrudeGeometry(arco, { depth: altura, bevelEnabled: false, curveSegments: 6 })
      partes.push(dente.rotateX(-Math.PI / 2).translate(0, base, 0))
    }
  }

  if (forma.perolas) {
    const { raio, distancia, y, quantidade } = forma.perolas
    for (let i = 0; i < quantidade; i++) {
      const angulo = (i / quantidade) * Math.PI * 2
      partes.push(
        new SphereGeometry(raio, 12, 8).translate(Math.cos(angulo) * distancia, y, Math.sin(angulo) * distancia),
      )
    }
  }

  if (forma.pontas) {
    const { raio, distancia, y, altura, quantidade } = forma.pontas
    for (let i = 0; i < quantidade; i++) {
      const angulo = (i / quantidade) * Math.PI * 2
      partes.push(
        new ConeGeometry(raio, altura, 5).translate(Math.cos(angulo) * distancia, y + altura / 2, Math.sin(angulo) * distancia),
      )
    }
  }

  if (forma.cruz) {
    const { base, altura, largura, espessura } = forma.cruz
    partes.push(new BoxGeometry(espessura, altura, espessura).translate(0, base + altura / 2, 0))
    partes.push(
      new BoxGeometry(largura, espessura, espessura).translate(0, base + altura * 0.45 + espessura / 2, 0),
    )
  }

  for (const { raio, espessura, y, inclinacao } of forma.aneis ?? []) {
    partes.push(
      new TorusGeometry(raio, espessura, 8, 40).rotateX(Math.PI / 2).rotateZ(inclinacao).translate(0, y, 0),
    )
  }

  const soltas = partes.map((parte) => (parte.index ? parte.toNonIndexed() : parte))
  const unida = mergeGeometries(soltas)
  // Sem vértices compartilhados, cada face recebe a própria normal e a quina fica viva.
  if (forma.facetas) unida.computeVertexNormals()
  for (const parte of [...partes, ...soltas]) parte.dispose()
  return unida
}
