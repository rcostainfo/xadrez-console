import { Link, Route, Switch } from 'wouter'
import { ProvedorDeConta } from './online/conta'
import { Inicio } from './paginas/Inicio'
import { Jogador } from './paginas/Jogador'
import { PartidaContraComputador } from './paginas/PartidaContraComputador'
import { PartidaLocal } from './paginas/PartidaLocal'
import { PartidaOnline } from './paginas/PartidaOnline'
import { Ranking } from './paginas/Ranking'
import { ProvedorDeTema } from './temas'

export function App() {
  return (
    <ProvedorDeTema>
      <ProvedorDeConta>
        <Switch>
          <Route path="/" component={Inicio} />
          <Route path="/local" component={PartidaLocal} />
          <Route path="/computador" component={PartidaContraComputador} />
          <Route path="/ranking" component={Ranking} />
          <Route path="/jogador/:nome">{({ nome }) => <Jogador key={nome} nome={nome} />}</Route>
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
      </ProvedorDeConta>
    </ProvedorDeTema>
  )
}
