import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'wouter'
import { Mesa } from '../interface/Mesa'
import { deUci, paraUci } from '../jogo/motor'
import { NOME_COR, sanEmPortugues } from '../jogo/nomes'
import { calcularEstado, type Lance } from '../jogo/partida'
import { corDeQuemResolve, julgar, solucaoEmSan, temasEmPortugues, type Problema } from '../jogo/problema'
import { api } from '../online/api'
import { comSinal, type RatingDeProblemas } from '../online/estado'

/** Pausa antes dos lances automáticos e tempo em que um lance errado fica à vista. */
const PAUSA_MS = 700

interface Tentativa {
  problema: Problema
  feitos: string[]
  /** Lance errado, mostrado por um instante. */
  errado: string | null
  /** Já errou ou pediu a solução: o que vier depois é treino. */
  falhou: boolean
  mostrandoSolucao: boolean
}

export function Problemas() {
  const [tentativa, setTentativa] = useState<Tentativa | null>(null)
  const [rating, setRating] = useState<RatingDeProblemas | null>(null)
  const [variacao, setVariacao] = useState<number | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)
  const [carregando, setCarregando] = useState(true)

  const proximo = useCallback(async () => {
    setCarregando(true)
    setAviso(null)
    try {
      const { problema, rating } = await api<{ problema: Problema; rating: RatingDeProblemas | null }>(
        '/problemas/proximo',
        {},
      )
      setTentativa({ problema, feitos: [], errado: null, falhou: false, mostrandoSolucao: false })
      setRating(rating)
      setVariacao(null)
    } catch (e) {
      setAviso((e as Error).message)
    }
    setCarregando(false)
  }, [])
  useEffect(() => void proximo(), [proximo])

  if (!tentativa) {
    return (
      <main className="centro">
        <div className="cartao">
          <h2>Problemas de tática</h2>
          {aviso ? (
            <>
              <p className="erro" role="alert">
                {aviso}
              </p>
              <button type="button" className="principal" disabled={carregando} onClick={proximo}>
                Tentar de novo
              </button>
            </>
          ) : (
            <p role="status">Escolhendo um problema…</p>
          )}
          <Link href="/" className="botao">
            Início
          </Link>
        </div>
      </main>
    )
  }

  async function responder(acertou: boolean) {
    if (!rating) return
    try {
      const resposta = await api<{ rating: RatingDeProblemas; variacao: number }>(
        `/problemas/${tentativa!.problema.id}/resposta`,
        { acertou },
      )
      setRating(resposta.rating)
      setVariacao(resposta.variacao)
    } catch (e) {
      setAviso(`Sua resposta não foi registrada. ${(e as Error).message}`)
    }
  }

  return (
    <Resolver
      tentativa={tentativa}
      aoMudar={setTentativa}
      aoResponder={responder}
      aoPedirProximo={proximo}
      carregando={carregando}
      rating={rating}
      variacao={variacao}
      aviso={aviso}
    />
  )
}

interface Props {
  tentativa: Tentativa
  aoMudar: (tentativa: Tentativa) => void
  /** Chamado uma vez por problema, no primeiro erro ou no acerto. */
  aoResponder: (acertou: boolean) => void
  aoPedirProximo: () => void
  carregando: boolean
  rating: RatingDeProblemas | null
  variacao: number | null
  aviso: string | null
}

function Resolver(props: Props) {
  const { tentativa, aoMudar, aoResponder, aoPedirProximo, carregando, rating, variacao, aviso } = props
  const { problema, feitos, errado, falhou, mostrandoSolucao } = tentativa
  const minhaCor = corDeQuemResolve(problema)
  const estado = useMemo(
    () =>
      calcularEstado({
        fen: problema.fen,
        lances: (errado ? [...feitos, errado] : feitos).map(deUci),
        encerramento: null,
      }),
    [problema, feitos, errado],
  )

  // Um mate diferente do previsto também termina o problema, e pode vir antes do fim da sequência.
  const resolvido = !errado && (feitos.length === problema.lances.length || estado.fim?.motivo === 'xeque-mate')
  const automatico = !resolvido && !errado && (mostrandoSolucao || feitos.length % 2 === 0)
  const minhaVez = !resolvido && !errado && !automatico

  useEffect(() => {
    if (!errado && !automatico) return
    const espera = setTimeout(
      () =>
        aoMudar(
          errado ? { ...tentativa, errado: null } : { ...tentativa, feitos: [...feitos, problema.lances[feitos.length]!] },
        ),
      PAUSA_MS,
    )
    return () => clearTimeout(espera)
  }, [errado, automatico, tentativa, feitos, problema, aoMudar])

  function jogar(lance: Lance) {
    const texto = paraUci(lance)
    const julgamento = julgar(problema, feitos, texto)
    if (julgamento === 'errado') {
      if (!falhou) aoResponder(false)
      aoMudar({ ...tentativa, errado: texto, falhou: true })
      return
    }
    if (julgamento === 'resolvido' && !falhou) aoResponder(true)
    aoMudar({ ...tentativa, feitos: [...feitos, texto] })
  }

  function verSolucao() {
    if (!falhou) aoResponder(false)
    aoMudar({ ...tentativa, falhou: true, mostrandoSolucao: true })
  }

  const temas = temasEmPortugues(problema)
  const [titulo, detalhe] = resolvido
    ? mostrandoSolucao
      ? ['Esta era a solução', 'Veja como ela funciona e tente o próximo.']
      : falhou
        ? ['Agora sim', 'Você encontrou a solução depois de errar.']
        : ['Problema resolvido', 'Você acertou de primeira.']
    : mostrandoSolucao
      ? ['Mostrando a solução', 'Acompanhe os lances no tabuleiro.']
      : errado
        ? ['Não é esse', 'Há um lance melhor.']
        : feitos.length === 0
          ? ['Observe', `O último lance das ${NOME_COR[minhaCor === 'w' ? 'b' : 'w']} criou uma chance.`]
          : [
              feitos.length > 1 ? 'Certo, continue' : falhou ? 'Tente de novo' : 'Sua vez',
              `Encontre o melhor lance das ${NOME_COR[minhaCor]}.`,
            ]

  return (
    <Mesa estado={estado} minhaCor={minhaCor} podeJogar={minhaVez} aoJogar={jogar}>
      {() => (
        <aside className="painel">
          <div className="situacao" role="status">
            <h1>{titulo}</h1>
            <p>{detalhe}</p>
          </div>

          {rating ? (
            <p className="rating-de-problemas">
              Seu rating
              <strong>
                {rating.valor}
                {variacao !== null && <span className="variacao"> {comSinal(variacao)}</span>}
              </strong>
            </p>
          ) : (
            <p className="nota">
              <Link href="/">Entre na sua conta</Link> para ter um rating de problemas e receber os do seu nível.
            </p>
          )}

          {resolvido && (
            <dl className="ficha">
              <div>
                <dt>Solução</dt>
                <dd>{solucaoEmSan(problema).map(sanEmPortugues).join(' ')}</dd>
              </div>
              <div>
                <dt>Dificuldade</dt>
                <dd>{problema.valor}</dd>
              </div>
              {temas.length > 0 && (
                <div>
                  <dt>Temas</dt>
                  <dd>{temas.join(', ')}</dd>
                </div>
              )}
            </dl>
          )}
          {aviso && (
            <p className="erro" role="alert">
              {aviso}
            </p>
          )}

          <div className="acoes">
            {resolvido ? (
              <button type="button" className="principal largo" disabled={carregando} onClick={aoPedirProximo}>
                Próximo problema
              </button>
            ) : (
              <button type="button" className="largo" disabled={!minhaVez} onClick={verSolucao}>
                Ver solução
              </button>
            )}
          </div>
          <p className="nota credito">
            Problemas do <a href="https://database.lichess.org/#puzzles">banco aberto do Lichess</a>.
          </p>
        </aside>
      )}
    </Mesa>
  )
}
