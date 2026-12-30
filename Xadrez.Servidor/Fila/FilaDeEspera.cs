namespace Xadrez.Servidor.Fila;

public sealed record Ritmo(int Minutos, int Incremento)
{
    /// <summary>Poucas opções de propósito: dividir a fila demais aumentaria a espera.</summary>
    public static readonly IReadOnlyList<Ritmo> Ranqueados =
        [new(1, 0), new(3, 0), new(3, 2), new(5, 0), new(10, 0), new(15, 10)];
}

public sealed record Candidato(string UsuarioId, string ConexaoId, Ritmo Ritmo, double Rating, DateTimeOffset Desde);

/// <summary>
/// Escolhe quem joga com quem. Começa procurando ratings próximos e aceita diferenças maiores
/// conforme a espera aumenta. Não é segura para uso simultâneo; quem chama deve travar.
/// </summary>
public sealed class FilaDeEspera
{
    private const double DiferencaInicial = 100;
    private const double AumentoPorSegundo = 20;

    // Em ordem de chegada, com no máximo uma entrada por usuário.
    private readonly List<Candidato> _espera = [];

    /// <summary>Entra na fila e devolve a entrada anterior do mesmo usuário, que perde o lugar.</summary>
    public Candidato? Entrar(Candidato candidato)
    {
        Candidato? anterior = _espera.Find(c => c.UsuarioId == candidato.UsuarioId);
        if (anterior != null)
        {
            _espera.Remove(anterior);
        }
        _espera.Add(candidato);
        return anterior;
    }

    public bool Sair(string conexaoId) => _espera.RemoveAll(c => c.ConexaoId == conexaoId) > 0;

    /// <summary>Retira da fila e devolve os pares formados. Quem espera há mais tempo escolhe primeiro.</summary>
    public List<(Candidato, Candidato)> Emparelhar(DateTimeOffset agora)
    {
        var pares = new List<(Candidato, Candidato)>();
        for (int i = 0; i < _espera.Count; i++)
        {
            Candidato a = _espera[i];
            Candidato? melhor = _espera.Skip(i + 1)
                .Where(b => b.Ritmo == a.Ritmo && Diferenca(a, b) <= Tolerancia(a, agora))
                .MinBy(b => Diferenca(a, b));
            if (melhor != null)
            {
                pares.Add((a, melhor));
                _espera.Remove(melhor);
                _espera.RemoveAt(i--);
            }
        }
        return pares;
    }

    private static double Diferenca(Candidato a, Candidato b) => Math.Abs(a.Rating - b.Rating);

    // Vale a tolerância de quem espera há mais tempo: com poucos jogadores, achar alguém importa mais.
    private static double Tolerancia(Candidato c, DateTimeOffset agora) =>
        DiferencaInicial + AumentoPorSegundo * (agora - c.Desde).TotalSeconds;
}
