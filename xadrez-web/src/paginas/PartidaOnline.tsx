import { useMemo, useState, type ReactNode } from 'react'
import { Link } from 'wouter'
import { Adicionar } from '../interface/BotaoDeAmizade'
import { Denunciar } from '../interface/Denunciar'
import { FormularioDeConta } from '../interface/FormularioDeConta'
import { MensagensDaPartida } from '../interface/MensagensDaPartida'
import { Mesa } from '../interface/Mesa'
import { Painel } from '../interface/Painel'
import { Relogio } from '../interface/Relogio'
import { NOME_COR } from '../jogo/nomes'
import { adversaria, type Cor, type Lance } from '../jogo/partida'
import { useAmigos } from '../online/amigos'
import { useConta } from '../online/conta'
import {
  comSinal,
  corLocal,
  descreverRitmo,
  escreverLance,
  FRASES,
  jogadorDe,
  minhaCorEm,
  montarEstado,
  relogioDe,
  type EstadoPublico,
} from '../online/estado'
import { usePartidaOnline, type FraseDita, type PartidaRecebida } from '../online/usePartidaOnline'

type Chamar = ReturnType<typeof usePartidaOnline>['chamar']

export function PartidaOnline({ id }: { id: string }) {
  const { eu } = useConta()
  if (eu === undefined) return <Moldura>{null}</Moldura>
  if (eu === null) {
    return (
      <Moldura>
        <FormularioDeConta chamada="Você recebeu um convite para jogar. Escolha um nome para jogar." />
      </Moldura>
    )
  }
  return <Conectada key={`${id} ${eu}`} id={id} eu={eu} />
}

function Conectada({ id, eu }: { id: string; eu: string }) {
  const { partida, dita, conectado, erroFatal, aviso, chamar } = usePartidaOnline(id)

  if (erroFatal) {
    return (
      <Moldura>
        <div className="cartao">
          <h2>Não foi possível abrir a partida</h2>
          <p>{erroFatal}</p>
          <Link href="/" className="botao principal">
            Voltar ao início
          </Link>
        </div>
      </Moldura>
    )
  }
  if (!partida) {
    return (
      <Moldura>
        <p role="status">Conectando…</p>
      </Moldura>
    )
  }

  const { estado } = partida
  // Convite cancelado, ou partida que nem começou: não há tabuleiro para mostrar.
  if (!estado.brancas || !estado.pretas) {
    return <Convite partida={estado} eu={eu} conectado={conectado} aviso={aviso} chamar={chamar} />
  }
  return <EmJogo partida={partida} dita={dita} eu={eu} conectado={conectado} aviso={aviso} chamar={chamar} />
}

interface PropsConvite {
  partida: EstadoPublico
  eu: string
  conectado: boolean
  aviso: string | null
  chamar: Chamar
}

function Convite({ partida, eu, conectado, aviso, chamar }: PropsConvite) {
  const meu = partida.criador === eu
  const { convidado } = partida
  const paraOutro = !meu && convidado !== null && convidado !== eu
  const corLivre = NOME_COR[partida.brancas ? 'b' : 'w']
  const corDoCriador = NOME_COR[partida.brancas ? 'w' : 'b']

  if (partida.status === 'cancelada') {
    return (
      <Moldura>
        <div className="cartao">
          <h2>Convite encerrado</h2>
          <p>{convidado ? 'O desafio foi cancelado, recusado ou passou de 24 horas.' : 'Ele foi cancelado ou passou de 24 horas.'}</p>
          <Link href="/" className="botao principal">
            Voltar ao início
          </Link>
        </div>
      </Moldura>
    )
  }

  return (
    <Moldura>
      <div className="cartao">
        {meu ? (
          <>
            <h2>{convidado ? `Desafio para ${convidado}` : 'Chame seu adversário'}</h2>
            <p>
              {!convidado && 'Envie este link. '}A partida de {descreverRitmo(partida)} começa quando a pessoa aceitar, e você joga com as{' '}
              {corDoCriador}.
            </p>
            {!convidado && <LinkDoConvite />}
            <p role="status">Esperando {convidado ?? 'alguém'} aceitar…</p>
          </>
        ) : (
          <>
            <h2>
              {partida.criador} quer jogar com {paraOutro ? convidado : 'você'}
            </h2>
            <p>
              Partida de {descreverRitmo(partida)}.{' '}
              {paraOutro ? 'Este desafio é para outra pessoa.' : `Você joga com as ${corLivre}.`}
            </p>
          </>
        )}
        {(aviso || !conectado) && (
          <p className="erro" role="alert">
            {conectado ? aviso : 'Sem conexão. Tentando de novo…'}
          </p>
        )}
        {meu ? (
          <button type="button" disabled={!conectado} onClick={() => chamar('CancelarConvite')}>
            Cancelar {convidado ? 'desafio' : 'convite'}
          </button>
        ) : paraOutro ? (
          <Link href="/" className="botao principal">
            Voltar ao início
          </Link>
        ) : (
          <>
            <button type="button" className="principal" disabled={!conectado} onClick={() => chamar('Entrar')}>
              Aceitar e jogar
            </button>
            {convidado && (
              <button type="button" disabled={!conectado} onClick={() => chamar('CancelarConvite')}>
                Recusar
              </button>
            )}
          </>
        )}
      </div>
    </Moldura>
  )
}

function LinkDoConvite() {
  const [copiado, setCopiado] = useState(false)
  const link = location.href

  async function enviar() {
    try {
      if ('share' in navigator && matchMedia('(pointer: coarse)').matches) {
        await navigator.share({ title: 'Partida de xadrez', url: link })
      } else {
        await navigator.clipboard.writeText(link)
        setCopiado(true)
      }
    } catch {
      // Compartilhamento cancelado ou bloqueado: o link continua visível para copiar à mão.
    }
  }

  return (
    <div className="convite">
      <input readOnly value={link} aria-label="Link do convite" onFocus={(e) => e.target.select()} />
      {('clipboard' in navigator || 'share' in navigator) && (
        <button type="button" className="principal" onClick={enviar}>
          {copiado ? 'Copiado' : 'Enviar link'}
        </button>
      )}
    </div>
  )
}

interface PropsEmJogo {
  partida: PartidaRecebida
  dita: FraseDita | null
  eu: string
  conectado: boolean
  aviso: string | null
  chamar: Chamar
}

function EmJogo({ partida: { estado: partida, recebidoEm }, dita, eu, conectado, aviso, chamar }: PropsEmJogo) {
  const [enviado, setEnviado] = useState<{ lance: string; meioLance: number } | null>(null)
  // O lance enviado aparece na hora; assim que o servidor avança, vale o que ele disser.
  const pendente = enviado?.meioLance === partida.lances.length && partida.status === 'emAndamento' ? enviado.lance : null
  const estado = useMemo(() => montarEstado(partida, pendente), [partida, pendente])

  const minhaCor = minhaCorEm(partida, eu)
  const emAndamento = partida.status === 'emAndamento'
  const minhaVez = emAndamento && minhaCor === estado.vez
  const oferta = partida.ofertaDeEmpate && corLocal(partida.ofertaDeEmpate)
  const relogio = relogioDe(partida)
  const { lista } = useAmigos()
  const autor = dita && jogadorDe(partida, corLocal(dita.cor))!.nome
  const adversario = minhaCor && jogadorDe(partida, adversaria(minhaCor))!.nome

  async function jogar(lance: Lance) {
    const texto = escreverLance(lance)
    const meioLance = partida.lances.length
    setEnviado({ lance: texto, meioLance })
    if (!(await chamar('Jogar', texto, meioLance))) setEnviado(null)
  }

  return (
    <Mesa estado={estado} minhaCor={minhaCor ?? 'w'} podeJogar={minhaVez && conectado} aoJogar={jogar}>
      {(lado, tema) => (
        <Painel
          estado={estado}
          tema={tema}
          lado={lado}
          titulo={tituloDe(partida, minhaCor, minhaVez, estado.fim?.vencedor ?? null)}
          detalhe={detalheDe(partida, estado.fim?.motivo, estado.reiEmXeque !== null)}
          aviso={conectado ? aviso : 'Sem conexão. Tentando de novo…'}
          jogador={(cor) => <Nome partida={partida} cor={cor} />}
          relogio={(cor) => (
            <Relogio
              ms={cor === 'w' ? partida.brancasMs : partida.pretasMs}
              recebidoEm={recebidoEm}
              correndo={relogio === cor}
            />
          )}
        >
          {dita && autor && !lista?.bloqueados.includes(autor) && (
            <p className="largo fala" role="status">
              <strong>{autor}:</strong> {FRASES.find(([id]) => id === dita.frase)?.[1]}
            </p>
          )}
          {emAndamento && minhaCor && (
            <>
              {oferta === minhaCor && <p className="largo">Oferta de empate enviada.</p>}
              {oferta && oferta !== minhaCor && (
                <>
                  <p className="largo">Seu adversário oferece empate.</p>
                  <button type="button" className="principal" onClick={() => chamar('ResponderEmpate', true)}>
                    Aceitar empate
                  </button>
                  <button type="button" onClick={() => chamar('ResponderEmpate', false)}>
                    Recusar
                  </button>
                </>
              )}
              {minhaVez && estado.podeReivindicarEmpate && (
                <button type="button" className="largo" onClick={() => chamar('ReivindicarEmpate')}>
                  Reivindicar empate
                </button>
              )}
              <button
                type="button"
                disabled={!partida.podeOferecerEmpate || !conectado}
                onClick={() => chamar('OferecerEmpate')}
              >
                Oferecer empate
              </button>
              <Desistir desistivel={partida.relogioCorrendo || partida.torneio !== null} desabilitado={!conectado} aoConfirmar={() => chamar('Desistir')} />
            </>
          )}
          {partida.status === 'terminada' && partida.lances.length > 0 && (
            <Link href={`/analise/${partida.id}`} className="botao largo">
              Analisar partida
            </Link>
          )}
          {!emAndamento && (
            <Link href={partida.torneio ? `/torneios/${partida.torneio}` : '/'} className="botao principal largo">
              {partida.torneio ? 'Voltar ao torneio' : 'Nova partida'}
            </Link>
          )}
          {adversario && (
            <MensagensDaPartida
              adversario={adversario}
              desabilitado={!conectado}
              aoDizer={(frase) => void chamar('Dizer', frase)}
            />
          )}
          {!emAndamento && adversario && (
            <>
              <Adicionar nome={adversario} className="largo" />
              <Denunciar nome={adversario} partida={partida.id} />
            </>
          )}
        </Painel>
      )}
    </Mesa>
  )
}

/** Desistir não tem volta numa partida online, então pede um segundo toque. */
function Desistir(props: { desistivel: boolean; desabilitado: boolean; aoConfirmar: () => void }) {
  const [confirmando, setConfirmando] = useState(false)
  const nome = props.desistivel ? 'Desistir' : 'Cancelar partida'
  return (
    <button
      type="button"
      className={confirmando ? 'perigo' : ''}
      disabled={props.desabilitado}
      onBlur={() => setConfirmando(false)}
      onClick={() => (confirmando ? props.aoConfirmar() : setConfirmando(true))}
    >
      {confirmando ? 'Confirmar' : nome}
    </button>
  )
}

function Nome({ partida, cor }: { partida: EstadoPublico; cor: Cor }) {
  const { nome, conectado, rating, variacao } = jogadorDe(partida, cor)!
  const situacao = conectado ? 'conectado' : 'desconectado'
  return (
    <>
      <span className={`presenca ${situacao}`} role="img" aria-label={situacao} title={situacao} />
      {nome}
      {rating !== null && (
        <span className="rating">
          {rating}
          {variacao !== null && <strong className="variacao"> {comSinal(variacao)}</strong>}
        </span>
      )}
    </>
  )
}

function tituloDe(partida: EstadoPublico, minhaCor: Cor | null, minhaVez: boolean, vencedor: Cor | null): string | undefined {
  if (partida.status === 'cancelada') return 'Partida cancelada'
  if (!minhaCor) return undefined
  if (partida.status === 'emAndamento') return minhaVez ? 'Sua vez' : 'Vez do adversário'
  if (!vencedor) return 'Empate'
  return vencedor === minhaCor ? 'Você venceu' : 'Você perdeu'
}

function detalheDe(partida: EstadoPublico, motivo: string | undefined, emXeque: boolean): string | undefined {
  if (partida.status === 'cancelada') return 'Ela terminou antes de os dois jogarem.'
  if (motivo) return `Por ${motivo}`
  if (partida.prazoDoPrimeiroLanceMs !== null) {
    return partida.torneio
      ? 'Quem não jogar em 1 minuto perde a partida'
      : 'Cada um tem 2 minutos para o primeiro lance'
  }
  return emXeque ? 'O rei está em xeque' : undefined
}

function Moldura({ children }: { children: ReactNode }) {
  return <main className="centro">{children}</main>
}
