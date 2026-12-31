using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Xadrez.Core;

namespace Xadrez.Carga;

public sealed record Lado(string Nome);
public sealed record Estado(string Id, string Status, Lado? Brancas, Lado? Pretas, string[] Lances);
public sealed record Criada(string Id);

/// <summary>Um navegador com o site aberto. Faz os mesmos pedidos e conexões que as páginas fariam.</summary>
public sealed class Jogador(Uri site, string nome, Medidas medidas)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    /// <summary>Quando cada lance saiu, para medir quanto demorou a aparecer para o adversário.</summary>
    private static readonly ConcurrentDictionary<(string Partida, int Lance), long> Enviados = new();

    /// <summary>Meios-lances até alguém desistir.</summary>
    private const int Tamanho = 50;

    private readonly CookieContainer _cookies = new();
    private HttpClient _http = null!;
    private HubConnection _avisos = null!;

    public string Nome => nome;

    public async Task AbrirSiteAsync()
    {
        _http = new HttpClient(new SocketsHttpHandler { CookieContainer = _cookies }) { BaseAddress = site, Timeout = TimeSpan.FromSeconds(20) };
        await PostAsync("cadastro", "conta/registrar", new { nome, senha = "cavalo come peao" });
        _avisos = Conexao("avisos");
        _avisos.On("amigos", () => _ = ListarAmigosAsync());
        _avisos.On<JsonElement>("mensagem", m =>
        {
            if (m.GetProperty("de").GetString() != nome)
            {
                _ = ListarAmigosAsync();
            }
        });
        await _avisos.StartAsync();
    }

    public Task ListarAmigosAsync() => GetAsync("lista de amigos", "amigos");

    public async Task FazerAmizadeAsync(Jogador outro)
    {
        await PostAsync("amizade", "amigos/pedir", new { nome = outro.Nome });
        await outro.PostAsync("amizade", "amigos/aceitar", new { nome });
    }

    public Task EscreverAsync(Jogador amigo) => PostAsync("mensagem", $"conversas/{amigo.Nome}", new { texto = "Boa partida até aqui!" });

    public async Task<string> DesafiarAsync(Jogador amigo)
    {
        using HttpResponseMessage r = await PostAsync("desafio", "amigos/desafiar", new { nome = amigo.Nome, minutos = 10, incremento = 5 });
        return (await r.Content.ReadFromJsonAsync<Criada>(Json))!.Id;
    }

    public async Task<string> ProcurarAsync(CancellationToken fim)
    {
        var achou = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using HubConnection fila = Conexao("fila");
        fila.On<string>("encontrada", achou.SetResult);
        fila.On("falhou", () => achou.TrySetException(new InvalidOperationException("a fila não criou a partida")));
        await fila.StartAsync(fim);
        await fila.InvokeAsync("Procurar", 5, 0, fim);
        return await achou.Task.WaitAsync(TimeSpan.FromSeconds(60), fim);
    }

    public Task InscreverAsync(int torneio) => PostAsync("inscrição", $"torneios/{torneio}/entrar", new { });

    /// <summary>Fica na página do torneio, buscando a classificação a cada mudança, até receber uma partida.</summary>
    public async Task<string> EsperarNoTorneioAsync(int torneio, CancellationToken fim)
    {
        var comecou = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using HubConnection pagina = Conexao("torneio");
        pagina.On("mudou", () => _ = GetAsync("página do torneio", $"torneios/{torneio}"));
        pagina.On<string>("partida", id => comecou.TrySetResult(id));
        await GetAsync("página do torneio", $"torneios/{torneio}");
        await pagina.StartAsync(fim);
        await pagina.InvokeAsync("Acompanhar", torneio, fim);
        return await comecou.Task.WaitAsync(fim);
    }

    /// <param name="pensar">Tempo médio por lance.</param>
    public async Task JogarAsync(string id, bool entrar, TimeSpan pensar, CancellationToken fim)
    {
        var acabou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using HubConnection mesa = Conexao("partida");
        int respondido = -1;
        mesa.On<Estado>("estado", e =>
        {
            int n = e.Lances.Length;
            bool minhaVez = (n % 2 == 0 ? e.Brancas : e.Pretas)?.Nome == nome;
            if (e.Status is "terminada" or "cancelada")
            {
                acabou.TrySetResult();
            }
            else if (e.Status == "emAndamento" && minhaVez && n > Interlocked.Exchange(ref respondido, n))
            {
                if (Enviados.TryRemove((id, n), out long saiu))
                {
                    medidas.Tempo("lance até o adversário", saiu);
                }
                _ = ResponderAsync(mesa, id, e.Lances, pensar, fim);
            }
        });
        await mesa.StartAsync(fim);
        await mesa.InvokeAsync("Acompanhar", id, fim);
        if (entrar)
        {
            await mesa.InvokeAsync("Entrar", fim);
        }
        await acabou.Task.WaitAsync(TimeSpan.FromMinutes(12), fim);
    }

    private async Task ResponderAsync(HubConnection mesa, string id, string[] lances, TimeSpan pensar, CancellationToken fim)
    {
        try
        {
            await Task.Delay(pensar * (0.5 + Random.Shared.NextDouble()), fim);
            if (lances.Length >= Tamanho)
            {
                await mesa.InvokeAsync("Desistir", fim);
                return;
            }
            Situacao situacao = lances.Aggregate(Situacao.Inicial, (s, l) => s.Aplicar(Lance.Ler(l)));
            Lance lance = situacao.LancesLegais[Random.Shared.Next(situacao.LancesLegais.Count)];
            long agora = Stopwatch.GetTimestamp();
            Enviados[(id, lances.Length + 1)] = agora;
            await mesa.InvokeAsync("Jogar", lance.ToString(), lances.Length, fim);
            medidas.Tempo("lance confirmado", agora);
        }
        catch (Exception e) when (!fim.IsCancellationRequested)
        {
            medidas.Erro("lance", e);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private HubConnection Conexao(string hub)
    {
        HubConnection conexao = new HubConnectionBuilder()
            .WithUrl(new Uri(site, $"/hub/{hub}"), o => o.Cookies = _cookies)
            .AddJsonProtocol(o => o.PayloadSerializerOptions = Json)
            .WithServerTimeout(TimeSpan.FromSeconds(15))
            .WithKeepAliveInterval(TimeSpan.FromSeconds(5))
            .Build();
        conexao.Closed += e =>
        {
            if (e != null)
            {
                medidas.Erro($"conexão {hub} caiu", e);
            }
            return Task.CompletedTask;
        };
        return conexao;
    }

    private async Task GetAsync(string medida, string caminho)
    {
        long agora = Stopwatch.GetTimestamp();
        try
        {
            using HttpResponseMessage r = await _http.GetAsync($"/api/{caminho}");
            Conferir(medida, r);
            medidas.Tempo(medida, agora);
        }
        catch (Exception e)
        {
            medidas.Erro(medida, e);
        }
    }

    private async Task<HttpResponseMessage> PostAsync(string medida, string caminho, object corpo)
    {
        long agora = Stopwatch.GetTimestamp();
        HttpResponseMessage r = await _http.PostAsJsonAsync($"/api/{caminho}", corpo);
        Conferir(medida, r);
        medidas.Tempo(medida, agora);
        return r;
    }

    private static void Conferir(string medida, HttpResponseMessage r)
    {
        if (!r.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"{medida} respondeu {(int)r.StatusCode}");
        }
    }
}
