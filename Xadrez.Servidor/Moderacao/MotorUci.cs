using System.Diagnostics;

namespace Xadrez.Servidor.Moderacao;

/// <param name="MelhorLance">Em coordenadas, ou null se a partida acabou.</param>
/// <param name="Pontos">Vantagem de quem tem a vez, em centésimos de peão.</param>
public readonly record struct Avaliacao(string? MelhorLance, int Pontos);

/// <summary>Conversa com um motor de xadrez em outro processo, pelo protocolo UCI. Um pedido por vez.</summary>
public sealed class MotorUci : IDisposable
{
    public const int PontosDeMate = 10_000;
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(30);

    private readonly Process _processo;

    private MotorUci(Process processo) => _processo = processo;

    public static async Task<MotorUci> AbrirAsync(string comando, IEnumerable<string> argumentos, CancellationToken cancelamento)
    {
        var inicio = new ProcessStartInfo(comando, argumentos)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        var motor = new MotorUci(Process.Start(inicio)!);
        try
        {
            try
            {
                // A análise pode esperar; as partidas em andamento, não.
                motor._processo.PriorityClass = ProcessPriorityClass.BelowNormal;
            }
            catch (Exception)
            {
                // Sem permissão para mudar a prioridade: segue com a normal.
            }
            await motor.EnviarAsync("uci");
            await motor.LerAteAsync(l => l == "uciok", cancelamento);
            return motor;
        }
        catch
        {
            motor.Dispose();
            throw;
        }
    }

    public async Task<Avaliacao> AvaliarAsync(string lances, int profundidade, CancellationToken cancelamento)
    {
        await EnviarAsync($"position startpos moves {lances}");
        await EnviarAsync($"go depth {profundidade}");
        int pontos = 0;
        string resposta = await LerAteAsync(linha =>
        {
            pontos = LerPontos(linha) ?? pontos;
            return linha.StartsWith("bestmove ", StringComparison.Ordinal);
        }, cancelamento);
        string melhor = resposta.Split(' ')[1];
        return new Avaliacao(melhor == "(none)" ? null : melhor, pontos);
    }

    internal static int? LerPontos(string linha)
    {
        string[] partes = linha.Split(' ');
        int i = Array.IndexOf(partes, "score");
        if (partes[0] != "info" || i < 0 || i + 2 >= partes.Length || !int.TryParse(partes[i + 2], out int valor))
        {
            return null;
        }
        // "mate 0" é quem tem a vez já em xeque-mate.
        return partes[i + 1] == "mate" ? (valor > 0 ? PontosDeMate : -PontosDeMate) : valor;
    }

    private async Task EnviarAsync(string linha)
    {
        await _processo.StandardInput.WriteLineAsync(linha);
        await _processo.StandardInput.FlushAsync();
    }

    private async Task<string> LerAteAsync(Predicate<string> fim, CancellationToken cancelamento)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        limite.CancelAfter(Limite);
        while (true)
        {
            string linha = await _processo.StandardOutput.ReadLineAsync(limite.Token)
                ?? throw new IOException("O motor de análise parou de responder.");
            if (fim(linha))
            {
                return linha;
            }
        }
    }

    public void Dispose()
    {
        try
        {
            _processo.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // Já tinha terminado.
        }
        _processo.Dispose();
    }
}
