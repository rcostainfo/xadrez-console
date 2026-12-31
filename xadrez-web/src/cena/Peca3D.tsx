import { useFrame, type ThreeEvent } from '@react-three/fiber'
import { useLayoutEffect, useRef } from 'react'
import type { BufferGeometry, Group, Material } from 'three'
import type { PecaEmJogo } from '../jogo/partida'
import { GIRO_DA_PECA } from './geometria'
import { centroDaCasa } from './posicao'

const DURACAO = 0.32
const DURACAO_DA_SAIDA = 0.5
const DURACAO_DA_QUEDA = 0.7
/** Onde some a peça capturada: fora do tabuleiro, do lado mais próximo. */
const FORA = 5.3
const TOMBO = 1.46
/** Raio da base do rei: deitado, ele fica apoiado nela. */
const RAIO_DO_PE = 0.38

interface Props {
  peca: PecaEmJogo
  geometria: BufferGeometry
  geometriaDeClique: BufferGeometry
  material: Material
  /** Rei de quem perdeu, deitado no tabuleiro. */
  tombada: boolean
  semMovimento: boolean
  aoClicar: (evento: ThreeEvent<MouseEvent>) => void
}

interface Pose {
  x: number
  z: number
  escala: number
  tombo: number
}

interface Animacao {
  t: number
  de: Pose
  para: Pose
  duracao: number
  salto: number
}

export function Peca3D({ peca, geometria, geometriaDeClique, material, tombada, semMovimento, aoClicar }: Props) {
  const grupo = useRef<Group>(null!)
  const pose = useRef<Pose | null>(null)
  const animacao = useRef<Animacao | null>(null)
  const [casaX, casaZ] = centroDaCasa(peca.casa)
  const { capturada, tipo } = peca

  /** Cai para a borda mais próxima do tabuleiro, onde costuma haver menos peças. */
  const paraOLado = Math.abs(casaX) > Math.abs(casaZ)
  const rumo = Math.sign(paraOLado ? casaX : casaZ)

  function posicionar({ x, z, escala, tombo }: Pose, altura = 0) {
    const g = grupo.current
    // Recua ao cair, para a ponta não passar muito da moldura nem sair da tela.
    const avanco = -rumo * RAIO_DO_PE * Math.sin(tombo)
    g.position.set(x + (paraOLado ? avanco : 0), altura + RAIO_DO_PE * Math.sin(tombo), z + (paraOLado ? 0 : avanco))
    g.rotation.set(paraOLado ? 0 : rumo * tombo, 0, paraOLado ? -rumo * tombo : 0)
    g.scale.setScalar(Math.max(0.0001, escala))
    g.visible = escala > 0
  }

  useLayoutEffect(() => {
    const para: Pose = {
      x: capturada ? Math.sign(casaX) * FORA : casaX,
      z: casaZ,
      escala: capturada ? 0 : 1,
      tombo: tombada ? TOMBO : 0,
    }
    const de = pose.current
    if (!de || semMovimento) {
      animacao.current = null
      pose.current = para
      posicionar(para)
      return
    }
    const mudouDeCasa = Math.hypot(para.x - de.x, para.z - de.z) > 0.01
    animacao.current = {
      // A capturada espera a outra peça chegar; o rei cai depois do último lance.
      t: capturada ? -0.35 : tombada ? -0.5 : 0,
      de: { ...de },
      para,
      duracao: capturada ? DURACAO_DA_SAIDA : tombada ? DURACAO_DA_QUEDA : DURACAO,
      // Só o cavalo salta alto; as outras apenas descolam do tabuleiro.
      salto: !mudouDeCasa ? 0 : capturada || de.escala === 0 ? 1.5 : tipo === 'n' ? 1.3 : 0.18,
    }
  }, [casaX, casaZ, capturada, tipo, tombada, semMovimento])

  useFrame(({ invalidate }, delta) => {
    const a = animacao.current
    if (!a) return
    // O primeiro quadro depois de um tempo parado traz um delta enorme; daí o limite.
    a.t = Math.min(1, a.t + Math.min(delta, 1 / 30) / a.duracao)
    const t = Math.max(0, a.t)
    const s = t * t * (3 - 2 * t)
    // A queda acelera, como a de qualquer objeto, e a peça que sai só encolhe no fim do caminho.
    const entre = (de: number, para: number, k = s) => de + (para - de) * k
    pose.current = {
      x: entre(a.de.x, a.para.x),
      z: entre(a.de.z, a.para.z),
      escala: entre(a.de.escala, a.para.escala, a.para.escala === 0 ? t ** 4 : s),
      tombo: entre(a.de.tombo, a.para.tombo, a.para.tombo > 0 ? t ** 3 : s),
    }
    posicionar(pose.current, Math.sin(Math.PI * s) * a.salto)
    if (a.t === 1) animacao.current = null
    invalidate()
  })

  return (
    <group ref={grupo}>
      <mesh
        geometry={geometria}
        material={material}
        rotation-y={peca.cor === 'w' ? GIRO_DA_PECA : GIRO_DA_PECA + Math.PI}
        castShadow
        receiveShadow
        raycast={() => null}
      />
      {!capturada && (
        <mesh visible={false} geometry={geometriaDeClique} userData={{ casa: peca.casa }} onClick={aoClicar} />
      )}
    </group>
  )
}
