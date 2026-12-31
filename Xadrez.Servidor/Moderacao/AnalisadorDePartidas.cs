using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Moderacao;

/// <summary>Seção "Analise" da configuração. Sem Comando, as partidas não são analisadas.</summary>
public sealed class OpcoesDeAnalise
{
    public string? Comando { get; set; }
    public string[] Argumentos { get; set; } = [];
    public int Profundidade { get; set; } = 12;
}

/// <summary>Analisa as partidas ranqueadas terminadas, uma por vez, para apontar suspeitas à moderação.</summary>
public sealed class AnalisadorDePartidas(
    IDbContextFactory<Banco> banco,
    OpcoesDeAnalise opcoes,
    TimeProvider relogio,
    ILogger<AnalisadorDePartidas> log) : BackgroundService
{
    /// <summary>Primeiros meios-lances, em que qualquer um pode repetir teoria decorada.</summary>
    private const int Abertura = 16;

    /// <summary>Acima desta vantagem quase tudo ganha, e acertar ou errar não diz nada.</summary>
    private const int Decidida = 500;

    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        if (string.IsNullOrEmpty(opcoes.Comando))
        {
            log.LogInformation("Análise de partidas desligada: Analise:Comando não configurado");
            return;
        }
        while (!cancelamento.IsCancellationRequested)
        {
            try
            {
                await AnalisarPendentesAsync(cancelamento);
            }
            catch (Exception e) when (!cancelamento.IsCancellationRequested)
            {
                log.LogError(e, "Falha na análise de partidas");
            }
            catch (OperationCanceledException)
            {
                return;
            }
            await Task.Delay(TimeSpan.FromMinutes(1), relogio, cancelamento).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Analisa tudo o que falta e devolve quantas partidas foram. O motor só fica aberto enquanto há trabalho.</summary>
    public async Task<int> AnalisarPendentesAsync(CancellationToken cancelamento)
    {
        MotorUci? motor = null;
        int total = 0;
        try
        {
            while (true)
            {
                await using Banco db = await banco.CreateDbContextAsync(cancelamento);
                PartidaOnline? partida = await db.Partidas.AsNoTracking()
                    .Where(p => p.Ranqueada && p.Status == StatusDaPartida.Terminada
                        && !db.Analises.Any(a => a.PartidaId == p.Id))
                    .OrderBy(p => p.TerminadaEm)
                    .FirstOrDefaultAsync(cancelamento);
                if (partida == null)
                {
                    return total;
                }

                (Precisao brancas, Precisao pretas) = (default, default);
                if (partida.ListaDeLances.Count > Abertura)
                {
                    motor ??= await MotorUci.AbrirAsync(opcoes.Comando!, opcoes.Argumentos, cancelamento);
                    try
                    {
                        (brancas, pretas) = await AnalisarAsync(motor, partida.ListaDeLances, cancelamento);
                    }
                    catch (Exception e) when (!cancelamento.IsCancellationRequested)
                    {
                        // Grava vazia mesmo assim: uma partida problemática não pode travar as outras.
                        log.LogError(e, "Falha ao analisar a partida {Id}", partida.Id);
                        motor.Dispose();
                        motor = null;
                    }
                }
                db.Analises.Add(Analise.De(partida.Id, brancas, pretas, relogio.GetUtcNow()));
                await db.SaveChangesAsync(cancelamento);
                total++;
            }
        }
        finally
        {
            motor?.Dispose();
        }
    }

    private async Task<(Precisao, Precisao)> AnalisarAsync(MotorUci motor, IReadOnlyList<string> lances,
        CancellationToken cancelamento)
    {
        // Uma avaliação antes de cada lance e uma depois do último.
        var avaliacoes = new Avaliacao[lances.Count + 1];
        for (int i = Abertura; i <= lances.Count; i++)
        {
            avaliacoes[i] = await motor.AvaliarAsync(string.Join(' ', lances.Take(i)), opcoes.Profundidade, cancelamento);
        }
        return Medir(lances, avaliacoes);
    }

    internal static (Precisao Brancas, Precisao Pretas) Medir(IReadOnlyList<string> lances, IReadOnlyList<Avaliacao> avaliacoes)
    {
        var lados = new Precisao[2];
        Situacao situacao = Situacao.Inicial;
        for (int i = 0; i < lances.Count; i++)
        {
            bool forcado = situacao.LancesLegais.Count == 1;
            situacao = situacao.Aplicar(Lance.Ler(lances[i]));
            int antes = avaliacoes[i].Pontos;
            if (i < Abertura || forcado || Math.Abs(antes) > Decidida)
            {
                continue;
            }
            bool acertou = lances[i] == avaliacoes[i].MelhorLance;
            // A avaliação seguinte é do ponto de vista do adversário, daí a soma.
            int perda = acertou ? 0 : Math.Clamp(antes + avaliacoes[i + 1].Pontos, 0, Decidida);
            ref Precisao lado = ref lados[i % 2];
            lado = new Precisao(lado.Lances + 1, lado.Perda + perda, lado.Acertos + (acertou ? 1 : 0));
        }
        return (lados[0], lados[1]);
    }
}
