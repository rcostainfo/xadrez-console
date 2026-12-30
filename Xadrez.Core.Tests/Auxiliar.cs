namespace Xadrez.Core.Tests;

static class Auxiliar
{
    /// <summary>Joga lances em coordenadas separados por espaço, como "e2e4 e7e5".</summary>
    public static Partida Jogar(string lances, string fen = Fen.Inicial)
    {
        var partida = new Partida(Fen.Ler(fen));
        partida.JogarTodos(lances);
        return partida;
    }

    public static void JogarTodos(this Partida partida, string lances)
    {
        foreach (string lance in lances.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            partida.Jogar(Lance.Ler(lance));
        }
    }

    public static bool Permite(string fen, string lance) => Fen.Ler(fen).LancesLegais.Contains(Lance.Ler(lance));
}
