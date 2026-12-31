import { useEffect, useMemo } from 'react'
import { BufferGeometry, Color, Float32BufferAttribute } from 'three'
import type { Tema } from '../temas/tema'
import { sorteador } from './sorteio'

const ignorarClique = () => null

/** O que existe em volta do tabuleiro. */
export function Cenario({ tema }: { tema: Tema }) {
  const { tipo, mesa } = tema.cenario
  if (tipo === 'espaco') return <Espaco cor={mesa} />
  return (
    <>
      <fog attach="fog" args={[tema.interface.fundo, 22, 46]} />
      <mesh rotation-x={-Math.PI / 2} position-y={-0.32} receiveShadow raycast={ignorarClique}>
        <circleGeometry args={[60, 48]} />
        <meshStandardMaterial color={mesa} roughness={1} envMapIntensity={0.3} />
      </mesh>
      {tipo === 'castelo' && VELAS.map((v, i) => <Vela key={i} {...v} />)}
    </>
  )
}

// Ao lado do tabuleiro, fora do caminho entre a câmera e as peças.
const VELAS = [
  { x: -5.7, z: -2.6, altura: 1.5 },
  { x: -6.3, z: -1.7, altura: 0.9 },
  { x: 5.7, z: 2.6, altura: 1.5 },
  { x: 6.3, z: 1.7, altura: 0.9 },
]

function Vela({ x, z, altura }: { x: number; z: number; altura: number }) {
  return (
    <group position={[x, -0.32, z]}>
      <mesh position-y={0.04} castShadow receiveShadow raycast={ignorarClique}>
        <cylinderGeometry args={[0.4, 0.46, 0.08, 24]} />
        <meshStandardMaterial color="#8a6a35" metalness={0.8} roughness={0.4} />
      </mesh>
      <mesh position-y={altura / 2 + 0.08} castShadow raycast={ignorarClique}>
        <cylinderGeometry args={[0.2, 0.22, altura, 20]} />
        <meshStandardMaterial color="#f0dfb8" roughness={0.6} emissive="#ff9a3c" emissiveIntensity={0.12} />
      </mesh>
      <mesh position-y={altura + 0.27} scale={[0.09, 0.2, 0.09]} raycast={ignorarClique}>
        <sphereGeometry args={[1, 12, 12]} />
        <meshBasicMaterial color="#ffd27a" toneMapped={false} />
      </mesh>
      {altura > 1 && <pointLight position-y={altura + 0.5} color="#ff9d45" intensity={14} distance={11} />}
    </group>
  )
}

function Espaco({ cor }: { cor: string }) {
  const estrelas = useMemo(criarEstrelas, [])
  useEffect(() => () => estrelas.dispose(), [estrelas])
  return (
    <>
      <points geometry={estrelas} raycast={ignorarClique}>
        <pointsMaterial size={2.2} sizeAttenuation={false} vertexColors toneMapped={false} />
      </points>
      {/* Um planeta de cada lado: os dois jogadores veem um. */}
      <Planeta posicao={[-15, -17, -22]} raio={9} cor={cor} />
      <Planeta posicao={[17, -20, 20]} raio={7} cor="#b5562f" />
    </>
  )
}

function Planeta({ posicao, raio, cor }: { posicao: [number, number, number]; raio: number; cor: string }) {
  return (
    <mesh position={posicao} raycast={ignorarClique}>
      <sphereGeometry args={[raio, 48, 32]} />
      <meshStandardMaterial color={cor} roughness={1} envMapIntensity={0} />
    </mesh>
  )
}

function criarEstrelas(): BufferGeometry {
  const sorteio = sorteador(11)
  const posicoes: number[] = []
  const cores: number[] = []
  const cor = new Color()
  for (let i = 0; i < 1400; i++) {
    const y = sorteio() * 2 - 1
    const angulo = sorteio() * Math.PI * 2
    const r = Math.sqrt(1 - y * y) * 55
    posicoes.push(Math.cos(angulo) * r, y * 55, Math.sin(angulo) * r)
    cor.setHSL(0.55 + sorteio() * 0.12, 0.6, 0.35 + sorteio() ** 2 * 0.6)
    cores.push(cor.r, cor.g, cor.b)
  }
  return new BufferGeometry()
    .setAttribute('position', new Float32BufferAttribute(posicoes, 3))
    .setAttribute('color', new Float32BufferAttribute(cores, 3))
}
