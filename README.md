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
| `Xadrez.Servidor` | Contas, convites, fila, rating, relógio, moderação e partidas em tempo real (ASP.NET Core, SignalR, PostgreSQL) |
| `Xadrez.Servidor.Tests` | Testes do servidor; precisam do banco no ar |
| `Xadrez.Carga` | Simula jogadores para medir quanto o servidor aguenta; só na própria máquina (uso em `Program.cs`) |
| `publicacao` | Arquivos para colocar o site no ar com Docker |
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
No GitHub, eles rodam sozinhos em cada PR (`.github/workflows/testes.yml`).

Para mudar o banco, altere as classes e rode
`dotnet ef migrations add Nome --project Xadrez.Servidor -o Dados/Migracoes`.

As partidas da fila valem rating (Glicko-2), separado em bullet, blitz e rápida conforme a duração
estimada; os convites por link são amistosos. Um jogador entra na tabela quando seu rating deixa de
ser provisório.

Contra o computador, o adversário é o [Stockfish.js 19](https://github.com/nmrugg/stockfish.js), que roda
no navegador e não precisa do servidor. Os arquivos ficam em `xadrez-web/public/stockfish`.

O mesmo Stockfish analisa as partidas terminadas, em `/analise`. A análise roda no navegador de quem a abre;
o servidor só entrega os lances, e nunca os de uma partida em andamento. Os lances são classificados pela
chance de vitória que custaram (5, 10 e 15 pontos: imprecisão, erro e erro grave).

Os problemas de tática vêm do [banco aberto do Lichess](https://database.lichess.org/#puzzles), em domínio
público (CC0). O servidor traz uma amostra de cerca de 9 mil, de todas as dificuldades, e a grava no banco na
primeira vez que inicia; `Xadrez.Servidor/Problemas/gerar.mjs` gera outra. Cada conta tem um rating de
problemas, que não entra no ranking.

Amigos aparecem em `/amigos`, com quem está online, e podem se desafiar sem link. Quem está com o site aberto
mantém uma conexão com `/hub/avisos`, por onde chegam pedidos, desafios e mensagens. Só amigos conversam livremente;
numa partida contra outra pessoa há apenas frases prontas (`Partidas/Frase.cs`).

Torneios, em `/torneios`, seguem o formato arena: enquanto o tempo não acaba, quem está livre e com a página do
torneio aberta recebe a próxima partida. Só a moderação cria torneios. A classificação não é gravada; ela é
sempre somada a partir das partidas (`Torneios/Placar.cs`).

Em desenvolvimento, os e-mails (confirmação e nova senha) aparecem no terminal do servidor.

O visual de cada tema fica em `xadrez-web/src/temas`: para criar outro, basta
um novo objeto `Tema` incluído na lista `TEMAS`. Os testes conferem o contraste e as medidas das peças.
Os sons são gerados pelo navegador (`xadrez-web/src/jogo/sons.ts`), com um timbre para cada tema.

## Moderação

As partidas ranqueadas são comparadas com o Stockfish depois de terminar. Quem joga parecido demais com ele,
ou é denunciado, aparece em `/moderacao`; a decisão é sempre de uma pessoa. Para dar esse acesso a uma conta:

```
dotnet run --project Xadrez.Servidor -- promover NOME
```

A análise fica desligada até `Analise:Comando` apontar para um Stockfish instalado. Na imagem Docker ela já
vem ligada.

Ninguém decide nem vê o próprio caso, então convém ter pelo menos duas pessoas na moderação.

## Limites de uso

Pedidos, convites, sorteios de problemas e conexões têm um limite por jogador ou por endereço. Os valores ficam em
`Xadrez.Servidor/Limites/Limites.cs` e podem ser trocados na configuração, como `Limites__PedidosPorMinuto=600`.

## Publicar

Em um servidor Linux com Docker e um domínio apontando para ele:

```
cd publicacao
cp .env.exemplo .env      # preencha endereço, senha do banco e e-mail
docker compose up -d --build
docker compose exec servidor dotnet Xadrez.Servidor.dll promover NOME
```

- **HTTPS:** o Caddy obtém e renova o certificado sozinho.
- **Atualizar:** `git pull` e o mesmo `docker compose up -d --build`. As partidas em andamento são retomadas.
- **Monitorar:** `https://seu-dominio/saude` responde `Healthy`; aponte para lá um serviço que avise quando cair.
  Os registros ficam em `docker compose logs servidor`.
- **Cópias do banco:** uma por dia em `publicacao/backups`, guardadas por 14 dias. Copie-as também para fora do
  servidor. Para restaurar, com o site parado:

```
docker compose stop servidor
docker compose exec -T banco pg_restore -U xadrez -d xadrez --clean --if-exists < backups/ARQUIVO.dump
docker compose start servidor
```

Antes de abrir ao público, revise `xadrez-web/src/paginas/Textos.tsx` (regras e política de privacidade).

## Licença

GNU GPL v3 (veja `LICENSE`), a mesma do Stockfish, incluído no site.
