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
| `xadrez-web` | Tabuleiro 3D no navegador (React + Three.js), por enquanto com partida local |

## Como usar

Requer o SDK do .NET 11.

```
dotnet run --project xadrez-console
dotnet test
```

No jogo, digite `ajuda` para ver os comandos.

### Versão web

Requer o Node.js 22.

```
cd xadrez-web
npm install
npm run dev
npm test
```

O visual de cada tema fica em `xadrez-web/src/temas`: para criar outro, basta um novo objeto `Tema`.
