import { useFrame, type ThreeEvent } from '@react-three/fiber'
import { useLayoutEffect, useRef } from 'react'
import type { BufferGeometry, Group, Material } from 'three'
import type { PecaEmJogo } from '../jogo/partida'
import { centroDaCasa } from './posicao'

const DURACAO = 0.32

interface Props {
  peca: PecaEmJogo
  geometria: BufferGeometry
  geometriaDeClique: BufferGeometry
  material: Material
  semMovimento: boolean
  aoClicar: (evento: ThreeEvent<MouseEvent>) => void
}

export function Peca3D({ peca, geometria, geometriaDeClique, material, semMovimento, aoClicar }: Props) {
  const grupo = useRef<Group>(null!)
  const animacao = useRef<{ t: number; de: [number, number, number] } | null>(null)
  const montada = useRef(false)
  const [x, z] = centroDaCasa(peca.casa)
  const escala = peca.capturada ? 0 : 1

  useLayoutEffect(() => {
    const g = grupo.current
    if (!montada.current || semMovimento) {
      montada.current = true
      animacao.current = null
      g.position.set(x, 0, z)
      g.scale.setScalar(escala || 0.0001)
      g.visible = escala > 0
    } else {
      g.visible = true
      animacao.current = { t: 0, de: [g.position.x, g.position.z, g.scale.x] }
    }
  }, [x, z, escala, semMovimento])

  useFrame(({ invalidate }, delta) => {
    const a = animacao.current
    if (!a) return
    // O primeiro quadro depois de um tempo parado traz um delta enorme; daí o limite.
    a.t = Math.min(1, a.t + Math.min(delta, 1 / 30) / DURACAO)
    const s = a.t * a.t * (3 - 2 * a.t)
    const g = grupo.current
    const [deX, deZ, deEscala] = a.de
    const distancia = Math.hypot(x - deX, z - deZ)
    // Só o cavalo salta alto; as outras apenas descolam do tabuleiro.
    const salto = distancia < 0.01 ? 0 : peca.tipo === 'n' ? 1.3 : 0.18
    g.position.set(deX + (x - deX) * s, Math.sin(Math.PI * s) * salto, deZ + (z - deZ) * s)
    g.scale.setScalar(Math.max(0.0001, deEscala + (escala - deEscala) * s))
    if (a.t === 1) {
      animacao.current = null
      g.visible = escala > 0
    }
    invalidate()
  })

  return (
    <group ref={grupo}>
      <mesh
        geometry={geometria}
        material={material}
        // O contorno do cavalo aponta para +x; quase de perfil ele fica reconhecível dos dois lados.
        rotation-y={peca.cor === 'w' ? Math.PI * 0.12 : Math.PI * 1.12}
        castShadow
        receiveShadow
        raycast={() => null}
      />
      {!peca.capturada && (
        <mesh visible={false} geometry={geometriaDeClique} userData={{ casa: peca.casa }} onClick={aoClicar} />
      )}
    </group>
  )
}
