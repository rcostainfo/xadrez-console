import { Link, Route, Switch } from 'wouter'
import { ProvedorDeConta } from './online/conta'
import { Inicio } from './paginas/Inicio'
import { PartidaLocal } from './paginas/PartidaLocal'
import { PartidaOnline } from './paginas/PartidaOnline'

export function App() {
  return (
    <ProvedorDeConta>
      <Switch>
        <Route path="/" component={Inicio} />
        <Route path="/local" component={PartidaLocal} />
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
  )
}
