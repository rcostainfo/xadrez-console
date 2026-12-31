# xadrez-console

Jogo de xadrez para dois jogadores no console, em C#.

Nasceu como projeto do curso da Udemy
["C# COMPLETO 2020 Programação Orientada a Objetos + Projetos"](https://www.udemy.com/course/programacao-orientada-a-objetos-csharp/)
e está evoluindo para servir de base a um site de xadrez 3D com ranking.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `Xadrez.Core` | Regras completas do xadrez, FEN, SAN e PGN. Não depende de interface |
| `Xadrez.Core.Tests` | Testes automatizados, incluindo perft |
| `xadrez-console` | Jogo no terminal |
| `Xadrez.Servidor` | Contas, convites, fila, rating, relógio e partidas em tempo real (ASP.NET Core, SignalR, PostgreSQL) |
| `Xadrez.Servidor.Tests` | Testes do servidor; precisam do banco no ar |
| `xadrez-web` | Site com tabuleiro 3D e temas (React + Three.js): partida local e online |

## Como usar

Requer o SDK do .NET 11.

```
dotnet run --project xadrez-console
dotnet test
```

No jogo, digite `ajuda` para ver os comandos.

### Versão web

Requer também o Node.js 22 e o Docker (ou Rancher Desktop), usado só para o banco de dados.

```
docker compose up -d
dotnet run --project Xadrez.Servidor
```

Em outro terminal:

```
cd xadrez-web
npm install
npm run dev
```

O servidor cria e atualiza as tabelas ao iniciar. Para jogar contra outro aparelho da mesma rede, use
`npm run dev -- --host` e abra o endereço "Network" nos dois.

Testes: `dotnet test` na raiz (com o banco no ar) e `npm test` em `xadrez-web`.

Para mudar o banco, altere as classes e rode
`dotnet ef migrations add Nome --project Xadrez.Servidor -o Dados/Migracoes`.

As partidas da fila valem rating (Glicko-2), separado em bullet, blitz e rápida conforme a duração
estimada; os convites por link são amistosos. Um jogador entra na tabela quando seu rating deixa de
ser provisório.

Contra o computador, o adversário é o [Stockfish.js 19](https://github.com/nmrugg/stockfish.js), que roda
no navegador e não precisa do servidor. Os arquivos ficam em `xadrez-web/public/stockfish`.

O visual de cada tema fica em `xadrez-web/src/temas`: para criar outro, basta
um novo objeto `Tema` incluído na lista `TEMAS`. Os testes conferem o contraste e as medidas das peças.

## Licença

GNU GPL v3 (veja `LICENSE`), a mesma do Stockfish, incluído no site.
