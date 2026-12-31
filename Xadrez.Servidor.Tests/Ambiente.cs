using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Xadrez.Core;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Email;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Tests;

/// <summary>
/// Um banco vazio e descartável no PostgreSQL de desenvolvimento (docker compose up -d).
/// Outro servidor pode ser indicado na variável XADREZ_BANCO_DE_TESTE.
/// </summary>
public sealed class Ambiente : IAsyncLifetime
{
    private readonly NpgsqlConnectionStringBuilder _conexao = new(
        Environment.GetEnvironmentVariable("XADREZ_BANCO_DE_TESTE")
        ?? "Host=localhost;Port=5433;Database=xadrez;Username=xadrez;Password=xadrez");

    private readonly string _banco = $"xadrez_teste_{Guid.NewGuid():N}";

    public FakeTimeProvider Relogio { get; } = new(DateTimeOffset.UtcNow);

    public CaixaDeEntrada Emails { get; } = new();

    public WebApplicationFactory<Program> Servidor { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await ExecutarAsync($"CREATE DATABASE {_banco}");
        Servidor = CriarServidor();
    }

    public async Task DisposeAsync()
    {
        await Servidor.DisposeAsync();
        await ExecutarAsync($"DROP DATABASE {_banco} WITH (FORCE)");
    }

    public async Task ReiniciarServidorAsync()
    {
        await Servidor.DisposeAsync();
        Servidor = CriarServidor();
        _ = Servidor.Server; // sem isto, só subiria no primeiro acesso
    }

    public async Task<Cliente> RegistrarAsync(string nome)
    {
        var cliente = new Cliente(this, nome);
        (await cliente.Http.PostAsJsonAsync("/api/conta/registrar", new { nome, senha = "senha-segura" }))
            .EnsureSuccessStatusCode();
        return cliente;
    }

    private WebApplicationFactory<Program> CriarServidor()
    {
        var conexao = new NpgsqlConnectionStringBuilder(_conexao.ConnectionString) { Database = _banco };
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Banco", conexao.ConnectionString);
            // Todos os clientes vêm do mesmo endereço, e aqui cada espera por mensagem é um pedido.
            foreach (string limite in new[] { "ContaPorMinuto", "PedidosPorMinuto", "SorteiosPorMinuto", "AcoesSeguidas" })
            {
                b.UseSetting($"Limites:{limite}", "100000");
            }
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(Relogio).AddSingleton<ICarteiro>(Emails));
        });
    }

    private async Task ExecutarAsync(string sql)
    {
        await using var conexao = new NpgsqlConnection(_conexao.ConnectionString);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexao);
        await comando.ExecuteNonQueryAsync();
    }
}

/// <summary>Guarda as mensagens em vez de enviar.</summary>
public sealed class CaixaDeEntrada : ICarteiro
{
    private readonly Channel<(string Para, string Texto)> _mensagens = Channel.CreateUnbounded<(string, string)>();

    public bool Ativo => true;

    public Task EnviarAsync(string para, string assunto, string texto) => _mensagens.Writer.WriteAsync((para, texto)).AsTask();

    /// <summary>Espera a próxima mensagem para o endereço e devolve os dados do link dela.</summary>
    public async Task<Dictionary<string, string>> LinkParaAsync(string email)
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await foreach (var (para, texto) in _mensagens.Reader.ReadAllAsync(limite.Token))
        {
            if (para == email)
            {
                string link = texto.Split('\n').Single(l => l.StartsWith("http", StringComparison.Ordinal)).Trim();
                return link.Split('#')[1].Split('&').Select(p => p.Split('=', 2))
                    .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));
            }
        }
        throw new InvalidOperationException();
    }

    public bool Vazia => _mensagens.Reader.Count == 0;
}

/// <summary>Um navegador: cookies próprios, chamadas à API e conexões em tempo real.</summary>
public sealed class Cliente(Ambiente ambiente, string nome)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly CookieContainer _cookies = new();

    public string Nome { get; } = nome;
    public HttpClient Http => ambiente.Servidor.CreateDefaultClient(new CookieContainerHandler(_cookies));

    public async Task<string> CriarPartidaAsync(string? cor = "branca", int minutos = 5)
    {
        var resposta = await Http.PostAsJsonAsync("/api/partidas", new { minutos, incremento = 0, cor });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<PartidaCriada>(Json))!.Id;
    }

    public async Task<Mesa> AcompanharAsync(string id)
    {
        HubConnection conexao = Conectar("/hub/partida");
        var mesa = new Mesa(conexao);
        await conexao.StartAsync();
        await conexao.InvokeAsync("Acompanhar", id);
        return mesa;
    }

    public async Task<NaFila> ProcurarAsync(int minutos, int incremento)
    {
        HubConnection conexao = Conectar("/hub/fila");
        var fila = new NaFila(conexao);
        await conexao.StartAsync();
        await conexao.InvokeAsync("Procurar", minutos, incremento);
        return fila;
    }

    public async Task<NosAvisos> OuvirAvisosAsync()
    {
        HubConnection conexao = Conectar("/hub/avisos");
        var avisos = new NosAvisos(conexao);
        await conexao.StartAsync();
        return avisos;
    }

    public async Task<NoTorneio> AbrirTorneioAsync(int id)
    {
        HubConnection conexao = Conectar("/hub/torneio");
        var pagina = new NoTorneio(conexao);
        await conexao.StartAsync();
        await conexao.InvokeAsync("Acompanhar", id);
        return pagina;
    }

    private HubConnection Conectar(string caminho)
    {
        var servidor = ambiente.Servidor.Server;
        return new HubConnectionBuilder()
            .WithUrl(new Uri(servidor.BaseAddress, caminho), o =>
            {
                o.Transports = HttpTransportType.LongPolling;
                o.HttpMessageHandlerFactory = _ => servidor.CreateHandler();
                o.Headers["Cookie"] = _cookies.GetCookieHeader(servidor.BaseAddress);
            })
            .AddJsonProtocol(o => o.PayloadSerializerOptions = Json)
            .Build();
    }
}

public sealed class NaFila : IAsyncDisposable
{
    private readonly TaskCompletionSource<string> _encontrada = new();
    private readonly TaskCompletionSource _substituida = new();
    private readonly HubConnection _conexao;

    public NaFila(HubConnection conexao)
    {
        _conexao = conexao;
        conexao.On<string>("encontrada", id => _encontrada.TrySetResult(id));
        conexao.On("substituida", () => _substituida.TrySetResult());
    }

    public Task<string> Encontrada => _encontrada.Task;
    public Task Substituida => _substituida.Task;

    public ValueTask DisposeAsync() => _conexao.DisposeAsync();
}

public sealed class NoTorneio : IAsyncDisposable
{
    private readonly Channel<string> _partidas = Channel.CreateUnbounded<string>();
    private readonly HubConnection _conexao;
    private int _mudancas;

    public NoTorneio(HubConnection conexao)
    {
        _conexao = conexao;
        conexao.On<string>("partida", id => _partidas.Writer.TryWrite(id));
        conexao.On("mudou", () => Interlocked.Increment(ref _mudancas));
    }

    public int Mudancas => Volatile.Read(ref _mudancas);

    public bool TemPartida => _partidas.Reader.Count > 0;

    /// <summary>A próxima partida, que já precisa ter sido anunciada.</summary>
    public string Partida => _partidas.Reader.TryRead(out string? id) ? id : throw new InvalidOperationException("Sem partida.");

    public ValueTask DisposeAsync() => _conexao.DisposeAsync();
}

public sealed class NosAvisos : IAsyncDisposable
{
    private readonly TaskCompletionSource _fechada = new();
    private readonly Channel<bool> _avisos = Channel.CreateUnbounded<bool>();
    private readonly Channel<MensagemPublica> _mensagens = Channel.CreateUnbounded<MensagemPublica>();
    private readonly HubConnection _conexao;

    public NosAvisos(HubConnection conexao)
    {
        _conexao = conexao;
        conexao.Closed += _ =>
        {
            _fechada.TrySetResult();
            return Task.CompletedTask;
        };
        conexao.On("amigos", () => _avisos.Writer.TryWrite(true));
        conexao.On<MensagemPublica>("mensagem", m => _mensagens.Writer.TryWrite(m));
    }

    public bool JaFechou => _fechada.Task.IsCompleted;

    /// <summary>Termina quando o servidor derruba ou recusa a conexão.</summary>
    public Task Fechada => _fechada.Task.WaitAsync(TimeSpan.FromSeconds(10));

    public async Task EsperarAsync()
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await _avisos.Reader.ReadAsync(limite.Token);
    }

    public async Task<MensagemPublica> MensagemAsync()
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        return await _mensagens.Reader.ReadAsync(limite.Token);
    }

    public ValueTask DisposeAsync() => _conexao.DisposeAsync();
}

public sealed class Mesa : IAsyncDisposable
{
    private readonly Channel<EstadoPublico> _estados = Channel.CreateUnbounded<EstadoPublico>();
    private readonly Channel<(Cor, Frase)> _frases = Channel.CreateUnbounded<(Cor, Frase)>();
    private readonly HubConnection _conexao;

    public Mesa(HubConnection conexao)
    {
        _conexao = conexao;
        conexao.On<EstadoPublico>("estado", e => _estados.Writer.TryWrite(e));
        conexao.On<Cor, Frase>("frase", (cor, frase) => _frases.Writer.TryWrite((cor, frase)));
    }

    public async Task<(Cor, Frase)> FraseAsync()
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        return await _frases.Reader.ReadAsync(limite.Token);
    }

    public Task ChamarAsync(string metodo, params object[] argumentos) =>
        _conexao.InvokeCoreAsync(metodo, argumentos);

    public Task JogarAsync(string lance, int meioLance) => ChamarAsync("Jogar", lance, meioLance);

    /// <summary>Espera chegar um estado que satisfaça a condição.</summary>
    public async Task<EstadoPublico> EsperarAsync(Func<EstadoPublico, bool> condicao)
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            EstadoPublico estado = await _estados.Reader.ReadAsync(limite.Token);
            if (condicao(estado))
            {
                return estado;
            }
        }
    }

    public ValueTask DisposeAsync() => _conexao.DisposeAsync();
}
