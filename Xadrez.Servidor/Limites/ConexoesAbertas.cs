using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Xadrez.Servidor.Contas;

namespace Xadrez.Servidor.Limites;

/// <summary>
/// Conhece todas as conexões em tempo real, para limitar o uso e derrubar as de quem trocou a senha.
/// O cookie só é conferido na abertura: sem isto, uma conexão continuaria valendo até cair.
/// Pressupõe um único processo de servidor.
/// </summary>
public sealed class ConexoesAbertas(OpcoesDeLimites opcoes, TimeProvider relogio) : IHubFilter
{
    private const string ChaveDoRitmo = "ritmo";

    private readonly Dictionary<string, HashSet<HubCallerContext>> _conexoes = [];
    private readonly Lock _trava = new();

    private sealed class Ritmo
    {
        public double Fichas;
        public DateTimeOffset Desde;
    }

    /// <summary>Fecha as conexões do jogador depois da resposta, quando o navegador dele já tem o cookie novo.</summary>
    public void DerrubarAoResponder(HttpContext http, string usuarioId) => http.Response.OnCompleted(() =>
    {
        Derrubar(usuarioId);
        return Task.CompletedTask;
    });

    private void Derrubar(string usuarioId)
    {
        HubCallerContext[] abertas;
        lock (_trava)
        {
            abertas = [.. _conexoes.GetValueOrDefault(usuarioId) ?? []];
        }
        foreach (HubCallerContext conexao in abertas)
        {
            conexao.Abort();
        }
    }

    public async Task OnConnectedAsync(HubLifetimeContext contexto, Func<HubLifetimeContext, Task> proximo)
    {
        // Entra na lista antes de conferir: uma troca de senha neste instante ainda a encontra.
        bool aceita = Registrar(contexto.Context);
        try
        {
            if (aceita && await contexto.ServiceProvider.GetRequiredService<SignInManager<Usuario>>()
                .ValidateSecurityStampAsync(contexto.Context.User) != null)
            {
                await proximo(contexto);
                return;
            }
        }
        catch
        {
            // Com erro na abertura, a conexão não passa por OnDisconnectedAsync.
            Esquecer(contexto.Context);
            throw;
        }
        // Janelas demais ou sessão encerrada. Uma exceção aqui encheria o log a cada tentativa.
        contexto.Context.Abort();
    }

    public Task OnDisconnectedAsync(HubLifetimeContext contexto, Exception? excecao, Func<HubLifetimeContext, Exception?, Task> proximo)
    {
        Esquecer(contexto.Context);
        return proximo(contexto, excecao);
    }

    // O SignalR atende uma chamada por vez em cada conexão, então a contagem dispensa trava.
    public ValueTask<object?> InvokeMethodAsync(HubInvocationContext contexto, Func<HubInvocationContext, ValueTask<object?>> proximo)
    {
        DateTimeOffset agora = relogio.GetUtcNow();
        if (!contexto.Context.Items.TryGetValue(ChaveDoRitmo, out object? guardado) || guardado is not Ritmo ritmo)
        {
            contexto.Context.Items[ChaveDoRitmo] = ritmo = new Ritmo { Fichas = opcoes.ChamadasSeguidas, Desde = agora };
        }
        ritmo.Fichas = Math.Min(opcoes.ChamadasSeguidas,
            ritmo.Fichas + (agora - ritmo.Desde).TotalSeconds * opcoes.ChamadasPorSegundo);
        ritmo.Desde = agora;
        if (ritmo.Fichas < 1)
        {
            throw new HubException("Rápido demais. Espere um pouco.");
        }
        ritmo.Fichas--;
        return proximo(contexto);
    }

    private bool Registrar(HubCallerContext conexao)
    {
        string id = UsuarioDe(conexao);
        lock (_trava)
        {
            if (!_conexoes.TryGetValue(id, out HashSet<HubCallerContext>? minhas))
            {
                _conexoes[id] = minhas = [];
            }
            return minhas.Count < opcoes.ConexoesPorJogador && minhas.Add(conexao);
        }
    }

    private void Esquecer(HubCallerContext conexao)
    {
        string id = UsuarioDe(conexao);
        lock (_trava)
        {
            if (_conexoes.TryGetValue(id, out HashSet<HubCallerContext>? minhas) && minhas.Remove(conexao) && minhas.Count == 0)
            {
                _conexoes.Remove(id);
            }
        }
    }

    private static string UsuarioDe(HubCallerContext conexao) => conexao.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
