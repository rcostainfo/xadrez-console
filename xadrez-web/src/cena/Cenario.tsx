import { useEffect, useLayoutEffect, useMemo, useRef } from 'react'
import {
  BufferGeometry,
  CanvasTexture,
  Color,
  Float32BufferAttribute,
  NearestFilter,
  Object3D,
  SRGBColorSpace,
  type InstancedMesh,
} from 'three'
import type { Tema } from '../temas/tema'
import { sorteador } from './sorteio'

const ignorarClique = () => null

/** O que existe em volta do tabuleiro. */
export function Cenario({ tema }: { tema: Tema }) {
  const { tipo, mesa } = tema.cenario
  if (tipo === 'espaco') return <Espaco cor={mesa} />
  if (tipo === 'cidade') return <Cidade cor={mesa} />
  return (
    <>
      <fog attach="fog" args={[tema.interface.fundo, 22, 46]} />
      <mesh rotation-x={-Math.PI / 2} position-y={-0.32} receiveShadow raycast={ignorarClique}>
        <circleGeometry args={[60, 48]} />
        <meshStandardMaterial color={mesa} roughness={1} envMapIntensity={0.3} />
      </mesh>
      {tipo === 'castelo' && VELAS.map((v, i) => <Vela key={i} {...v} />)}
      {tipo === 'gelo' && CRISTAIS.map((c, i) => <Cristal key={i} {...c} />)}
      {tipo === 'deserto' && PIRAMIDES.map((p, i) => <Piramide key={i} {...p} />)}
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

// Os dois jogadores veem a mesma quantidade de cada lado: a segunda metade é a primeira girada.
const nosDoisLados = <T extends { x: number; z: number }>(itens: T[]): T[] => [
  ...itens,
  ...itens.map((item) => ({ ...item, x: -item.x, z: -item.z })),
]

const CRISTAIS = nosDoisLados([
  { x: -5.9, z: -2.2, altura: 1.9, tombo: 0.12 },
  { x: -6.4, z: -1.5, altura: 1.1, tombo: 0.42 },
  { x: -5.6, z: -1.5, altura: 0.7, tombo: -0.4 },
  { x: -7.4, z: -7, altura: 3.4, tombo: 0.1 },
  { x: -8.6, z: -6.4, altura: 2, tombo: 0.35 },
  { x: 2.5, z: -9, altura: 2.4, tombo: -0.15 },
  { x: 3.5, z: -8.6, altura: 1.3, tombo: -0.4 },
])

function Cristal({ x, z, altura, tombo }: (typeof CRISTAIS)[number]) {
  return (
    <group position={[x, -0.4, z]} rotation-z={tombo}>
      <mesh position-y={altura * 0.35} castShadow receiveShadow raycast={ignorarClique}>
        <cylinderGeometry args={[altura * 0.17, altura * 0.13, altura * 0.7, 6]} />
        <meshStandardMaterial color="#a8dcf5" roughness={0.12} metalness={0.1} flatShading />
      </mesh>
      <mesh position-y={altura * 0.85} castShadow raycast={ignorarClique}>
        <coneGeometry args={[altura * 0.17, altura * 0.3, 6]} />
        <meshStandardMaterial color="#d3f0ff" roughness={0.12} metalness={0.1} flatShading />
      </mesh>
    </group>
  )
}

const PIRAMIDES = nosDoisLados([
  { x: -7.8, z: -8.5, lado: 4.4 },
  { x: -2.4, z: -11.5, lado: 3 },
  { x: 6.6, z: -9.5, lado: 2.2 },
  { x: -6.3, z: -1.6, lado: 1 },
])

function Piramide({ x, z, lado }: (typeof PIRAMIDES)[number]) {
  const altura = lado * 0.64
  return (
    <mesh position={[x, altura / 2 - 0.32, z]} rotation-y={Math.PI / 4} castShadow receiveShadow raycast={ignorarClique}>
      <coneGeometry args={[lado * Math.SQRT1_2, altura, 4]} />
      <meshStandardMaterial color="#d9ab62" roughness={0.95} flatShading />
    </mesh>
  )
}

/** Prédios vistos de cima, em volta do terraço onde está o tabuleiro. */
function Cidade({ cor }: { cor: string }) {
  const predios = useRef<InstancedMesh>(null!)
  const janelas = useMemo(criarJanelas, [])
  useEffect(() => () => janelas.dispose(), [janelas])

  useLayoutEffect(() => {
    const [sorteio, molde, tom] = [sorteador(23), new Object3D(), new Color()]
    LOTES.forEach(({ x, z }, i) => {
      const altura = 7 + sorteio() * 7
      molde.position.set(x, altura / 2 - 17, z)
      molde.scale.set(1.9 + sorteio() * 0.8, altura, 1.9 + sorteio() * 0.8)
      molde.updateMatrix()
      predios.current.setMatrixAt(i, molde.matrix)
      predios.current.setColorAt(i, tom.set(NEONS[Math.floor(sorteio() * NEONS.length)]!))
    })
    predios.current.instanceMatrix.needsUpdate = true
    predios.current.instanceColor!.needsUpdate = true
  }, [])

  return (
    <>
      <instancedMesh ref={predios} args={[undefined, undefined, LOTES.length]} frustumCulled={false} raycast={ignorarClique}>
        <boxGeometry />
        <meshBasicMaterial map={janelas} />
      </instancedMesh>
      <mesh position-y={-0.62} receiveShadow raycast={ignorarClique}>
        <boxGeometry args={[11.4, 0.6, 11.4]} />
        <meshStandardMaterial color={cor} roughness={0.35} metalness={0.4} />
      </mesh>
      {/* Letreiros nas bordas do terraço. */}
      {[1, -1].map((lado) => (
        <group key={lado}>
          <mesh position={[0, -0.3, lado * 5.6]} raycast={ignorarClique}>
            <boxGeometry args={[11.4, 0.07, 0.07]} />
            <meshBasicMaterial color="#ff2e97" toneMapped={false} />
          </mesh>
          <mesh position={[lado * 5.6, -0.3, 0]} raycast={ignorarClique}>
            <boxGeometry args={[0.07, 0.07, 11.4]} />
            <meshBasicMaterial color="#00e5ff" toneMapped={false} />
          </mesh>
        </group>
      ))}
    </>
  )
}

const NEONS = ['#ff7cc0', '#7feaff', '#b79bff', '#ffd98a']

/** Quarteirões em volta do terraço, sem nada embaixo dele. */
const LOTES = Array.from({ length: 13 * 13 }, (_, i) => ({ x: ((i % 13) - 6) * 3.6, z: (Math.floor(i / 13) - 6) * 3.6 })).filter(
  ({ x, z }) => Math.max(Math.abs(x), Math.abs(z)) > 7,
)

function criarJanelas(): CanvasTexture {
  const sorteio = sorteador(31)
  const tela = document.createElement('canvas')
  tela.width = 32
  tela.height = 64
  const ctx = tela.getContext('2d')!
  ctx.fillStyle = '#120a20'
  ctx.fillRect(0, 0, 32, 64)
  for (let y = 2; y < 64; y += 4) {
    for (let x = 2; x < 30; x += 4) {
      const luz = sorteio()
      ctx.fillStyle = luz > 0.8 ? '#ffffff' : luz > 0.55 ? '#5a4a78' : '#20143a'
      ctx.fillRect(x, y, 2, 2)
    }
  }
  const textura = new CanvasTexture(tela)
  textura.colorSpace = SRGBColorSpace
  textura.magFilter = NearestFilter
  return textura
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
