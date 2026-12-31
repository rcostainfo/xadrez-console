using System.Diagnostics;
using Xadrez.Carga;

// Simula jogadores num servidor de teste, nesta máquina, porque cria contas e partidas. O servidor precisa de
// Limites__ContaPorMinuto e Limites__PedidosPorMinuto altos: aqui todos têm o mesmo endereço.
// Uso: Xadrez.Carga MODO NÍVEIS [SEGUNDOS] [PENSAR] [TORNEIO]
//   MODO     amigos, fila, torneio ou plateia (100 jogam um torneio e o resto assiste à classificação)
//   NÍVEIS   quantos jogadores ao mesmo tempo, em ordem crescente, como 100,300,600
//   SEGUNDOS quanto medir cada nível (30)
//   PENSAR   segundos por lance, em média (3)
//   TORNEIO  id de um torneio em andamento

if (args.Length < 2)
{
    Console.WriteLine("Uso: Xadrez.Carga amigos|fila|torneio|plateia 100,300,600 [segundos] [pensar] [torneio]");
    return 1;
}
var site = new Uri(Environment.GetEnvironmentVariable("XADREZ_SITE") ?? "http://localhost:5080");
if (!site.IsLoopback)
{
    Console.WriteLine("Só contra um servidor nesta máquina.");
    return 1;
}
string modo = args[0];
int[] niveis = [.. args[1].Split(',').Select(int.Parse)];
var medir = TimeSpan.FromSeconds(args.Length > 2 ? int.Parse(args[2]) : 30);
var pensar = TimeSpan.FromSeconds(args.Length > 3 ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 3);
int torneio = args.Length > 4 ? int.Parse(args[4]) : 0;

ThreadPool.SetMinThreads(200, 200);
var medidas = new Medidas();
var jogadores = new List<Jogador>();
using var fim = new CancellationTokenSource();
string sufixo = Guid.NewGuid().ToString("N")[..6];
Process? servidor = Process.GetProcessesByName("Xadrez.Servidor").FirstOrDefault();

foreach (int nivel in niveis)
{
    var relogio = Stopwatch.StartNew();
    Jogador[] novos = [.. Enumerable.Range(jogadores.Count, nivel - jogadores.Count).Select(i => new Jogador(site, $"c{sufixo}_{i}", medidas))];
    await Parallel.ForEachAsync(novos, new ParallelOptions { MaxDegreeOfParallelism = 16 }, async (j, _) => await j.AbrirSiteAsync());
    jogadores.AddRange(novos);
    Console.WriteLine($"{nivel} jogadores ({modo}); {novos.Length} contas criadas em {relogio.Elapsed.TotalSeconds:F0} s");
    foreach (Jogador[] par in novos.Chunk(2))
    {
        if (modo == "plateia" && jogadores.IndexOf(par[0]) >= 100)
        {
            foreach (Jogador j in par)
            {
                _ = RepetirAsync(async () => await j.EsperarNoTorneioAsync(torneio, fim.Token));
            }
            continue;
        }
        if (modo == "amigos")
        {
            _ = RepetirAsync(async () => await JogarComAmigoAsync(par[0], par[1]), antes: () => par[0].FazerAmizadeAsync(par[1]));
            continue;
        }
        foreach (Jogador j in par)
        {
            _ = modo == "fila"
                ? RepetirAsync(async () => await j.JogarAsync(await j.ProcurarAsync(fim.Token), false, pensar, fim.Token))
                : RepetirAsync(async () => await j.JogarAsync(await j.EsperarNoTorneioAsync(torneio, fim.Token), false, pensar, fim.Token),
                    antes: () => j.InscreverAsync(torneio));
        }
    }

    // As partidas começam espalhadas; só depois a carga fica estável.
    await Task.Delay(TimeSpan.FromSeconds(10));
    medidas.Zerar();
    servidor?.Refresh();
    TimeSpan cpuAntes = servidor?.TotalProcessorTime ?? default, minhaAntes = Process.GetCurrentProcess().TotalProcessorTime;
    relogio.Restart();
    await Task.Delay(medir);
    TimeSpan durou = relogio.Elapsed;
    servidor?.Refresh();
    double Nucleos(TimeSpan depois, TimeSpan antes) => (depois - antes) / durou;
    Console.WriteLine($"    servidor {Nucleos(servidor?.TotalProcessorTime ?? default, cpuAntes):F2} núcleos, {servidor?.WorkingSet64 / 1048576} MB; "
        + $"simulador {Nucleos(Process.GetCurrentProcess().TotalProcessorTime, minhaAntes):F2} núcleos");
    medidas.Mostrar(durou);
    if (medidas.P95("lance confirmado") > 1000 || medidas.Erros > nivel)
    {
        Console.WriteLine("Parando: o servidor não acompanha mais.");
        break;
    }
}
fim.Cancel();
return 0;

async Task RepetirAsync(Func<Task> partida, Func<Task>? antes = null)
{
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(Random.Shared.NextDouble() * 5), fim.Token);
        await (antes?.Invoke() ?? Task.CompletedTask);
    }
    catch (Exception e)
    {
        medidas.Erro("preparação", e);
        return;
    }
    while (!fim.IsCancellationRequested)
    {
        try
        {
            await partida();
        }
        catch (Exception e)
        {
            if (!fim.IsCancellationRequested)
            {
                medidas.Erro("partida", e);
                await Task.Delay(2000);
            }
        }
    }
}

async Task JogarComAmigoAsync(Jogador a, Jogador b)
{
    string id = await a.DesafiarAsync(b);
    using var acabou = CancellationTokenSource.CreateLinkedTokenSource(fim.Token);
    Task conversa = ConversarAsync(a, b, acabou.Token);
    Task doA = a.JogarAsync(id, false, pensar, fim.Token);
    await Task.WhenAll(doA, b.JogarAsync(id, true, pensar, fim.Token));
    acabou.Cancel();
    await conversa;
}

async Task ConversarAsync(Jogador a, Jogador b, CancellationToken ate)
{
    while (!ate.IsCancellationRequested)
    {
        await Task.Delay(TimeSpan.FromSeconds(20 + Random.Shared.NextDouble() * 20), ate).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!ate.IsCancellationRequested)
        {
            try
            {
                await a.EscreverAsync(b);
                (a, b) = (b, a);
            }
            catch (Exception e)
            {
                medidas.Erro("mensagem", e);
            }
        }
    }
}
