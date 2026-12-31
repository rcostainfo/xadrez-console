import type { Mensagem } from './amigos'

/** Junta mensagens sem repetir, na ordem de envio: a mesma pode chegar pela busca, pelo aviso e pelo envio. */
export function juntar(atuais: Mensagem[], novas: Mensagem[]): Mensagem[] {
  const porId = new Map([...atuais, ...novas].map((m) => [m.id, m]))
  return [...porId.values()].sort((a, b) => a.id - b.id)
}

/** Só a hora, se foi hoje; senão, também o dia. */
export function quando(enviadaEm: string, agora = new Date()): string {
  const data = new Date(enviadaEm)
  const hora = data.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
  return data.toDateString() === agora.toDateString()
    ? hora
    : `${data.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })} ${hora}`
}
