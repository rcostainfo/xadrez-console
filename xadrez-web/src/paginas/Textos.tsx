import { Link } from 'wouter'
import { Pagina } from '../interface/Pagina'
import { useConta } from '../online/conta'

export function Regras() {
  return (
    <Pagina titulo="Regras do site">
      <div className="texto">
        <h2>Jogue com a sua cabeça</h2>
        <p>
          Nas partidas pela internet, não use programas de xadrez, livros, bancos de partidas nem a ajuda de outras
          pessoas. Para treinar com um programa, use a partida contra o computador.
        </p>
        <h2>Jogue para valer</h2>
        <p>
          Não combine resultados, não perca de propósito e não use mais de uma conta para mudar o rating de ninguém.
        </p>
        <h2>Respeite os outros</h2>
        <p>Não use nomes ofensivos, não ofenda nem assedie ninguém nas conversas e não se passe por outra pessoa.</p>
        <h2>O que acontece com quem descumpre</h2>
        <p>
          Um programa analisa as partidas ranqueadas e aponta o que parece suspeito, e os jogadores podem denunciar. Uma
          pessoa sempre avalia o caso antes de qualquer punição. Quem descumprir as regras pode ser suspenso e verá o
          motivo na página da conta.
        </p>
        <h2>O site</h2>
        <p>
          O serviço é gratuito e oferecido como está, sem garantia de funcionar o tempo todo. O programa é livre, sob a
          licença GPL v3: <a href="https://github.com/rcostainfo/xadrez-console">veja o código-fonte</a>.
        </p>
      </div>
    </Pagina>
  )
}

export function Privacidade() {
  const { site } = useConta()
  return (
    <Pagina titulo="Política de privacidade">
      <div className="texto">
        <p>Guardamos só o necessário para o jogo funcionar. Não há anúncios, rastreadores nem venda de dados.</p>
        <h2>O que guardamos</h2>
        <ul>
          <li>Nome de jogador, senha (de forma que nem nós conseguimos lê-la) e a data em que a conta foi criada.</li>
          <li>E-mail, se você quiser informar. Ele só serve para recuperar a senha.</li>
          <li>Suas partidas, com lances, horários e resultados, seus ratings e a análise das partidas ranqueadas.</li>
          <li>Os torneios em que você se inscreveu.</li>
          <li>Os problemas que você resolveu, com a data e se acertou.</li>
          <li>Seus amigos, pedidos de amizade, quem você bloqueou e as conversas com seus amigos.</li>
          <li>Denúncias que você fizer ou receber e as decisões sobre elas.</li>
        </ul>
        <p>
          Seu endereço de internet (IP) é usado na hora, para barrar excesso de tentativas de login, e não é gravado no
          banco de dados.
        </p>
        <h2>O que os outros veem</h2>
        <p>
          Seu nome, ratings, partidas, participação em torneios e total de problemas certos e errados são públicos dentro do site. Seus amigos veem
          também quando você está com o site aberto. Seu e-mail, sua lista de amigos e quem você bloqueou não aparecem para
          ninguém, e só a moderação vê as denúncias.
        </p>
        <p>
          As conversas são só dos dois participantes, mas não são criptografadas de ponta a ponta. Se um deles denunciar a
          conversa, a moderação lê as últimas 20 mensagens dela.
        </p>
        <h2>Para que usamos</h2>
        <p>
          Para oferecer o jogo que você pediu ao criar a conta e, por interesse legítimo, para manter as partidas justas.
          A análise automática só aponta casos; quem decide uma suspensão é uma pessoa, e você pode contestar.
        </p>
        <h2>Com quem compartilhamos</h2>
        <p>
          Com ninguém além das empresas que hospedam o site e entregam os e-mails, que só processam os dados para nós, ou
          quando a lei obrigar.
        </p>
        <h2>Neste navegador</h2>
        <p>
          Usamos um cookie, apenas para manter você na conta. O tema, as preferências e as partidas sem internet ficam no
          próprio navegador.
        </p>
        <h2>Por quanto tempo</h2>
        <p>
          Enquanto a conta existir. Ao excluí-la, apagamos nome, e-mail, senha, ratings, problemas, amizades e conversas (também para o outro participante); as partidas e a
          classificação dos torneios que você jogou ficam no histórico com um nome aleatório. As cópias de segurança são apagadas em até 14 dias.
        </p>
        <h2>Seus direitos</h2>
        <p>
          Pela Lei Geral de Proteção de Dados (LGPD), você pode ver, corrigir, levar e apagar seus dados. Baixar sua cópia e
          excluir a conta você faz sozinho, na <Link href="/conta">página da conta</Link>.
          {site.contato && (
            <>
              {' '}
              Para o resto, escreva para <a href={`mailto:${site.contato}`}>{site.contato}</a>.
            </>
          )}
        </p>
        <h2>Crianças</h2>
        <p>Menores de 12 anos só podem ter conta com a autorização de um responsável.</p>
      </div>
    </Pagina>
  )
}
