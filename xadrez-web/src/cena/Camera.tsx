import { OrbitControls } from '@react-three/drei'
import { useFrame, useThree } from '@react-three/fiber'
import { useEffect, useMemo, useRef } from 'react'
import { PerspectiveCamera, Spherical, Vector3 } from 'three'
import type { Cor } from '../jogo/partida'

const ALVO = new Vector3(0, 0.1, 0)
const DURACAO = 0.7

/** Pontos que precisam caber na tela: a borda do tabuleiro e o topo das peças. */
const LIMITES = [-4.55, 4.55].flatMap((x) =>
  [-4.55, 4.55].flatMap((z) => [new Vector3(x, -0.3, z), new Vector3(x * 0.88, 1.5, z * 0.88)]),
)

/** Menor distância em que o tabuleiro inteiro aparece nesta proporção de tela. */
function distanciaIdeal(polar: number, aspecto: number, fov: number): number {
  const camera = new PerspectiveCamera(fov, aspecto, 0.1, 100)
  for (let distancia = 7; distancia < 40; distancia += 0.25) {
    camera.position.setFromSphericalCoords(distancia, polar, 0).add(ALVO)
    camera.lookAt(ALVO)
    camera.updateMatrixWorld()
    const cabe = LIMITES.every((p) => {
      const { x, y } = p.clone().project(camera)
      return Math.abs(x) < 0.97 && Math.abs(y) < 0.95
    })
    if (cabe) return distancia
  }
  return 40
}

interface Props {
  deCima: boolean
  lado: Cor
  semMovimento: boolean
  /** Muda quando o jogador pede para recentralizar. */
  recentralizar: number
}

export function Camera({ deCima, lado, semMovimento, recentralizar }: Props) {
  const camera = useThree((s) => s.camera) as PerspectiveCamera
  const invalidate = useThree((s) => s.invalidate)
  const aspecto = useThree((s) => s.size.width / s.size.height)
  const animacao = useRef<{ t: number; de: Spherical; para: Spherical } | null>(null)
  const posicionada = useRef(false)

  const polar = deCima ? 0.001 : aspecto < 0.9 ? 0.72 : 0.8
  const distancia = useMemo(() => distanciaIdeal(polar, aspecto, camera.fov), [polar, aspecto, camera])

  useEffect(() => {
    const para = new Spherical(distancia, polar, lado === 'w' ? 0 : Math.PI)
    const de = new Spherical().setFromVector3(camera.position.clone().sub(ALVO))
    // Gira pelo caminho mais curto.
    de.theta = para.theta + Math.atan2(Math.sin(de.theta - para.theta), Math.cos(de.theta - para.theta))
    const imediato = !posicionada.current || semMovimento
    animacao.current = { t: imediato ? 1 : 0, de, para }
    posicionada.current = true
    invalidate()
  }, [camera, invalidate, distancia, polar, lado, semMovimento, recentralizar])

  useFrame((_, delta) => {
    const a = animacao.current
    if (!a) return
    a.t = Math.min(1, a.t + Math.min(delta, 1 / 30) / DURACAO)
    const s = a.t * a.t * (3 - 2 * a.t)
    const entre = (de: number, para: number) => de + (para - de) * s
    camera.position
      .setFromSphericalCoords(
        entre(a.de.radius, a.para.radius),
        entre(a.de.phi, a.para.phi),
        entre(a.de.theta, a.para.theta),
      )
      .add(ALVO)
    camera.lookAt(ALVO)
    if (a.t === 1) animacao.current = null
    invalidate()
  })

  return (
    <OrbitControls
      target={ALVO}
      enablePan={false}
      enableRotate={!deCima}
      enableDamping={false}
      minDistance={5}
      maxDistance={Math.max(18, distancia * 1.3)}
      maxPolarAngle={1.4}
      onStart={() => (animacao.current = null)}
    />
  )
}
