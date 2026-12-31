import { Environment, Lightformer } from '@react-three/drei'
import { Canvas, type ThreeEvent } from '@react-three/fiber'
import { useEffect, useMemo } from 'react'
import { MeshPhysicalMaterial, MeshStandardMaterial, type BufferGeometry } from 'three'
import { reiDerrotado, type Casa, type Cor, type Destino, type Estado, type Lance, type TipoPeca } from '../jogo/partida'
import type { Forma } from '../temas/formas'
import type { Tema } from '../temas/tema'
import { Camera } from './Camera'
import { Cenario } from './Cenario'
import { criarGeometria, criarGeometriaDeClique } from './geometria'
import { Peca3D } from './Peca3D'
import { casaNoPonto, centroDaCasa } from './posicao'
import { criarTexturaTabuleiro, LADO_TABULEIRO } from './texturaTabuleiro'

export interface PropsTabuleiro {
  estado: Estado
  tema: Tema
  lado: Cor
  selecionada: Casa | null
  destinos: Destino[]
  /** Lance indicado com uma seta. */
  sugestao: Lance | null
  aoEscolher: (casa: Casa) => void
}

interface Props extends PropsTabuleiro {
  deCima: boolean
  leve: boolean
  semMovimento: boolean
  recentralizar: number
}

/** Acima disto, em pixels, o gesto foi girar a câmera e não clicar. */
const TOLERANCIA_CLIQUE = 8

export default function Cena3D(props: Props) {
  const { tema, leve } = props
  return (
    <Canvas
      // Só redesenha quando algo muda: poupa bateria enquanto o jogador pensa.
      frameloop="demand"
      shadows={leve ? false : 'percentage'}
      dpr={leve ? 1 : [1, 2]}
      camera={{ fov: 35, near: 0.5, far: 80 }}
      aria-hidden
    >
      <color attach="background" args={[tema.interface.fundo]} />
      <Conteudo {...props} />
    </Canvas>
  )
}

function Conteudo(props: Props) {
  const { estado, tema, lado, selecionada, destinos, sugestao, aoEscolher, deCima, leve, semMovimento, recentralizar } = props
  const textura = useMemo(() => criarTexturaTabuleiro(tema), [tema])
  useEffect(() => () => textura.dispose(), [textura])

  const geometrias = useGeometrias(tema, criarGeometria)
  const geometriasDeClique = useGeometrias(tema, criarGeometriaDeClique)

  const materiais = useMemo(() => {
    const criar = (cor: Cor) => {
      const { cor: color, rugosidade: roughness, metal: metalness, verniz: clearcoat, brilho } = tema.pecas[cor]
      const comum = {
        color,
        roughness,
        metalness,
        emissive: brilho?.cor ?? '#000000',
        emissiveIntensity: brilho?.intensidade ?? 0,
      }
      return leve
        ? new MeshStandardMaterial(comum)
        : new MeshPhysicalMaterial({ ...comum, clearcoat, clearcoatRoughness: 0.25 })
    }
    return { w: criar('w'), b: criar('b') }
  }, [tema, leve])
  useEffect(() => () => Object.values(materiais).forEach((m) => m.dispose()), [materiais])

  const derrotado = reiDerrotado(estado)

  function clicar(evento: ThreeEvent<MouseEvent>) {
    evento.stopPropagation()
    if (evento.delta > TOLERANCIA_CLIQUE) return
    const casas = evento.intersections
      .map(({ object, point }) => (object.userData.casa as Casa | undefined) ?? casaNoPonto(point.x, point.z))
      .filter((casa) => casa !== null)
    // Uma peça alta pode encobrir a jogada: se ela não serve para nada agora, vale a que está atrás.
    const util = casas.find(
      (casa) => casa === selecionada || estado.destinos.has(casa) || destinos.some((d) => d.casa === casa),
    )
    const casa = util ?? casas[0]
    if (casa) aoEscolher(casa)
  }

  return (
    <>
      <Camera deCima={deCima} lado={lado} semMovimento={semMovimento} recentralizar={recentralizar} />

      <ambientLight intensity={tema.luz.ambiente} />
      <directionalLight
        position={[-6, 11, 4]}
        intensity={tema.luz.principal}
        color={tema.luz.cor}
        castShadow
        shadow-mapSize={[2048, 2048]}
        shadow-camera-left={-7}
        shadow-camera-right={7}
        shadow-camera-top={7}
        shadow-camera-bottom={-7}
        shadow-normalBias={0.03}
        shadow-radius={4}
      />
      {/* Reflexos do verniz: painéis de luz locais, sem baixar imagem de ambiente. */}
      <Environment resolution={128} frames={1}>
        <Lightformer position={[0, 6, -6]} scale={[10, 3, 1]} intensity={1.6} color={tema.luz.cor} />
        <Lightformer position={[-7, 4, 2]} scale={[3, 6, 1]} intensity={1.2} color={tema.luz.cor} />
        <Lightformer position={[7, 5, 4]} scale={[3, 6, 1]} intensity={0.8} color="#dcebff" />
      </Environment>

      <Cenario tema={tema} />
      <mesh position-y={-0.165} castShadow receiveShadow raycast={() => null}>
        <boxGeometry args={[LADO_TABULEIRO, 0.31, LADO_TABULEIRO]} />
        <meshStandardMaterial color={tema.tabuleiro.moldura.base} roughness={0.55} />
      </mesh>
      <mesh rotation-x={-Math.PI / 2} receiveShadow onClick={clicar}>
        <planeGeometry args={[LADO_TABULEIRO, LADO_TABULEIRO]} />
        <meshStandardMaterial map={textura} roughness={0.5} />
      </mesh>

      {estado.ultimo && (
        <>
          <Marca casa={estado.ultimo.origem} cor={tema.marcas.ultimo} opacidade={0.3} />
          <Marca casa={estado.ultimo.destino} cor={tema.marcas.ultimo} opacidade={0.42} />
        </>
      )}
      {estado.reiEmXeque && <Marca casa={estado.reiEmXeque} cor={tema.marcas.xeque} opacidade={0.75} />}
      {selecionada && <Marca casa={selecionada} cor={tema.marcas.selecao} opacidade={0.6} />}
      {destinos.map(({ casa, captura }) => (
        <Marca key={casa} casa={casa} cor={tema.marcas.destino} opacidade={0.9} forma={captura ? 'anel' : 'ponto'} />
      ))}

      {sugestao && <Seta lance={sugestao} cor={tema.marcas.destino} />}

      {estado.pecas.map((peca) => (
        <Peca3D
          key={peca.id}
          peca={peca}
          geometria={geometrias[peca.tipo]}
          geometriaDeClique={geometriasDeClique[peca.tipo]}
          material={materiais[peca.cor]}
          tombada={peca.id === derrotado?.id}
          semMovimento={semMovimento}
          aoClicar={clicar}
        />
      ))}
    </>
  )
}

/** Uma geometria por tipo de peça, compartilhada por todas as peças daquele tipo. */
function useGeometrias(tema: Tema, criar: (forma: Forma) => BufferGeometry) {
  const geometrias = useMemo(
    () =>
      Object.fromEntries(
        Object.entries(tema.formas).map(([tipo, forma]) => [tipo, criar(forma)]),
      ) as Record<TipoPeca, BufferGeometry>,
    [tema, criar],
  )
  useEffect(() => () => Object.values(geometrias).forEach((g) => g.dispose()), [geometrias])
  return geometrias
}

function Seta({ lance, cor }: { lance: Lance; cor: string }) {
  const [x, z] = centroDaCasa(lance.origem)
  const [xFim, zFim] = centroDaCasa(lance.destino)
  const comprimento = Math.hypot(xFim - x, zFim - z)
  // A haste começa fora do pé da peça e termina na base da ponta.
  const [inicio, fim] = [0.3, comprimento - 0.45]
  const material = <meshBasicMaterial color={cor} transparent opacity={0.9} depthWrite={false} toneMapped={false} />
  return (
    <group position={[x, 0.012, z]} rotation-y={Math.atan2(xFim - x, zFim - z)}>
      <mesh rotation-x={-Math.PI / 2} position-z={(inicio + fim) / 2} raycast={() => null}>
        <planeGeometry args={[0.16, fim - inicio]} />
        {material}
      </mesh>
      <mesh rotation={[-Math.PI / 2, 0, -Math.PI / 2]} position-z={comprimento - 0.3} raycast={() => null}>
        <circleGeometry args={[0.3, 3]} />
        {material}
      </mesh>
    </group>
  )
}

interface PropsMarca {
  casa: Casa
  cor: string
  opacidade: number
  forma?: 'casa' | 'ponto' | 'anel'
}

const ALTURA_MARCA = { casa: 0.004, ponto: 0.008, anel: 0.008 }

function Marca({ casa, cor, opacidade, forma = 'casa' }: PropsMarca) {
  const [x, z] = centroDaCasa(casa)
  return (
    <mesh rotation-x={-Math.PI / 2} position={[x, ALTURA_MARCA[forma], z]} raycast={() => null}>
      {forma === 'casa' && <planeGeometry args={[1, 1]} />}
      {forma === 'ponto' && <circleGeometry args={[0.15, 28]} />}
      {forma === 'anel' && <ringGeometry args={[0.39, 0.48, 40]} />}
      <meshBasicMaterial color={cor} transparent opacity={opacidade} depthWrite={false} toneMapped={false} />
    </mesh>
  )
}
