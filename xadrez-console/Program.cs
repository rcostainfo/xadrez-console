using System.Text;
using Xadrez.Core;
using xadrez_console;

Console.OutputEncoding = Encoding.UTF8;

var partida = new Partida();
string? aviso = null;

while (!partida.Terminada)
{
    Tela.Limpar();
    Tela.ImprimirPartida(partida);
    if (aviso != null)
    {
        Console.WriteLine();
        Console.WriteLine(aviso);
        aviso = null;
    }

    try
    {
        string? entrada = Tela.Perguntar("Origem, lance ou comando (\"ajuda\"): ");
        switch (entrada)
        {
            case null or "sair":
                return;
            case "ajuda":
                aviso = Tela.Ajuda;
                break;
            case "fen":
                aviso = Fen.Escrever(partida.Atual);
                break;
            case "pgn":
                aviso = Pgn.Escrever(partida);
                break;
            case "desistir":
                partida.Desistir(partida.Atual.Vez);
                break;
            case "empate":
                partida.ReivindicarEmpate();
                break;
            default:
                Lance? lance = LerLance(partida.Atual, entrada);
                if (lance == null)
                {
                    return;
                }
                partida.Jogar(lance.Value);
                break;
        }
    }
    catch (XadrezException e)
    {
        aviso = e.Message;
    }
}

Tela.Limpar();
Tela.ImprimirPartida(partida);
Console.WriteLine();
Console.WriteLine(Pgn.Escrever(partida));

// Aceita o lance inteiro ("e2e4") ou só a origem, mostrando então os destinos possíveis.
// Devolve null se a entrada acabar.
static Lance? LerLance(Situacao situacao, string entrada)
{
    Lance lance;
    if (entrada.Length > 2)
    {
        lance = Lance.Ler(entrada);
    }
    else
    {
        Posicao origem = Posicao.Ler(entrada);
        var destinos = situacao.LancesLegaisDe(origem).Select(l => l.Destino).ToHashSet();
        if (destinos.Count == 0)
        {
            throw new XadrezException(situacao.Tabuleiro[origem] switch
            {
                null => "Não existe peça na posição de origem escolhida!",
                { } peca when peca.Cor != situacao.Vez => "A peça de origem escolhida não é a sua!",
                _ => "Não há movimentos possíveis para a peça de origem escolhida!"
            });
        }

        Tela.Limpar();
        Tela.ImprimirTabuleiro(situacao.Tabuleiro, destinos);
        if (Tela.Perguntar("Destino: ") is not { } destino)
        {
            return null;
        }
        lance = new Lance(origem, Posicao.Ler(destino));
    }

    bool faltaPromocao = lance.Promocao == null && situacao.LancesLegais.Any(l =>
        l.Origem == lance.Origem && l.Destino == lance.Destino && l.Promocao != null);
    if (!faltaPromocao)
    {
        return lance;
    }
    return Tela.PerguntarPromocao() is { } tipo ? lance with { Promocao = tipo } : null;
}
