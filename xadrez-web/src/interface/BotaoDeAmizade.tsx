import { useState } from 'react'
import { relacaoCom, useAmigos, type AcaoDeAmizade } from '../online/amigos'
import { useConta } from '../online/conta'

const BOTOES: Record<AcaoDeAmizade, string> = {
  pedir: 'Adicionar amigo',
  aceitar: 'Aceitar pedido',
  remover: 'Remover',
  bloquear: 'Bloquear',
  desbloquear: 'Desbloquear',
}

interface PropsAcao {
  acao: AcaoDeAmizade
  nome: string
  rotulo?: string
  className?: string
  /** Pede um segundo toque. */
  confirmar?: boolean
}

/** Botão que muda a relação com um jogador e mostra o erro no próprio lugar. */
export function BotaoDeAmizade({ acao, nome, rotulo = BOTOES[acao], className = '', confirmar }: PropsAcao) {
  const { agir } = useAmigos()
  const [enviando, setEnviando] = useState(false)
  const [confirmando, setConfirmando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  async function clicar() {
    if (confirmar && !confirmando) {
      setConfirmando(true)
      return
    }
    setErro(null)
    setConfirmando(false)
    setEnviando(true)
    await agir(acao, nome).catch((e: Error) => setErro(e.message))
    setEnviando(false)
  }

  return (
    <>
      <button
        type="button"
        className={confirmando ? 'perigo' : className}
        aria-label={`${confirmando ? 'Confirmar: ' : ''}${rotulo} ${nome}`}
        disabled={enviando}
        onBlur={() => setConfirmando(false)}
        onClick={clicar}
      >
        {confirmando ? 'Confirmar' : rotulo}
      </button>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
    </>
  )
}

/** Convite de amizade conforme a relação atual; não mostra nada para quem já é amigo ou está bloqueado. */
export function Adicionar({ nome, className }: { nome: string; className?: string }) {
  const { eu } = useConta()
  const { lista } = useAmigos()
  if (!eu || !lista || nome === eu) return null
  switch (relacaoCom(lista, nome)) {
    case 'nenhuma':
      return <BotaoDeAmizade acao="pedir" nome={nome} className={className} />
    case 'pedidoRecebido':
      return <BotaoDeAmizade acao="aceitar" nome={nome} className={className} />
    case 'pedidoEnviado':
      return <p className={className}>Pedido de amizade enviado.</p>
    default:
      return null
  }
}
