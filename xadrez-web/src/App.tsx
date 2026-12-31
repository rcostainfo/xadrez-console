import { Link, Route, Switch } from 'wouter'
import { Avisos } from './interface/Avisos'
import { ProvedorDeAmigos } from './online/amigos'
import { ProvedorDeConta } from './online/conta'
import { Amigos } from './paginas/Amigos'
import { Analise } from './paginas/Analise'
import { ComAmigo } from './paginas/ComAmigo'
import { Conta } from './paginas/Conta'
import { Inicio } from './paginas/Inicio'
import { Jogador } from './paginas/Jogador'
import { ConfirmarEmail, EsqueciSenha, RedefinirSenha } from './paginas/Links'
import { Moderacao } from './paginas/Moderacao'
import { PartidaContraComputador } from './paginas/PartidaContraComputador'
import { PartidaLocal } from './paginas/PartidaLocal'
import { PartidaOnline } from './paginas/PartidaOnline'
import { Problemas } from './paginas/Problemas'
import { Ranking } from './paginas/Ranking'
import { Privacidade, Regras } from './paginas/Textos'
import { Torneio } from './paginas/Torneio'
import { Torneios } from './paginas/Torneios'
import { ProvedorDeTema } from './temas'

export function App() {
  return (
    <ProvedorDeTema>
      <ProvedorDeConta>
        <ProvedorDeAmigos>
          <Switch>
            <Route path="/" component={Inicio} />
            <Route path="/local" component={PartidaLocal} />
            <Route path="/computador" component={PartidaContraComputador} />
            <Route path="/problemas" component={Problemas} />
            <Route path="/amigos" component={Amigos} />
            <Route path="/amigos/:nome">{({ nome }) => <ComAmigo key={nome} nome={nome} />}</Route>
            <Route path="/ranking" component={Ranking} />
            <Route path="/torneios" component={Torneios} />
            <Route path="/torneios/:id">{({ id }) => <Torneio key={id} id={id} />}</Route>
            <Route path="/conta" component={Conta} />
            <Route path="/esqueci-senha" component={EsqueciSenha} />
            <Route path="/redefinir-senha" component={RedefinirSenha} />
            <Route path="/confirmar-email" component={ConfirmarEmail} />
            <Route path="/moderacao" component={Moderacao} />
            <Route path="/regras" component={Regras} />
            <Route path="/privacidade" component={Privacidade} />
            <Route path="/jogador/:nome">{({ nome }) => <Jogador key={nome} nome={nome} />}</Route>
            <Route path="/analise/:origem">{({ origem }) => <Analise key={origem} origem={origem} />}</Route>
            <Route path="/partida/:id">{({ id }) => <PartidaOnline id={id} />}</Route>
            <Route>
              <main className="centro">
                <div className="cartao">
                  <h2>Página não encontrada</h2>
                  <Link href="/" className="botao principal">
                    Voltar ao início
                  </Link>
                </div>
              </main>
            </Route>
          </Switch>
          <Avisos />
        </ProvedorDeAmigos>
      </ProvedorDeConta>
    </ProvedorDeTema>
  )
}
