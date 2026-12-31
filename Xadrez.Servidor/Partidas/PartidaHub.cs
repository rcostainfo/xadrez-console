using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Xadrez.Core;

namespace Xadrez.Servidor.Partidas;

/// <summary>Canal em tempo real. O cliente chama Acompanhar ao conectar e passa a receber "estado".</summary>
[Authorize]
public sealed class PartidaHub(GerenciadorDePartidas partidas) : Hub
{
    private const string ChaveDaPartida = "partida";

    private string UsuarioId => Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private string? PartidaAtual => Context.Items.TryGetValue(ChaveDaPartida, out object? id) ? id as string : null;

    private string PartidaId => PartidaAtual ?? throw new XadrezException("Acompanhe uma partida primeiro.");

    /// <summary>Cada conexão acompanha uma única partida.</summary>
    public async Task Acompanhar(string id)
    {
        if (PartidaAtual != null)
        {
            throw new XadrezException("Esta conexão já acompanha uma partida.");
        }
        // Marca antes de conectar: se a conexão cair no meio, OnDisconnectedAsync ainda desfaz a presença.
        Context.Items[ChaveDaPartida] = id;
        try
        {
            await partidas.ConectarAsync(id, UsuarioId, Context.ConnectionId);
        }
        catch
        {
            Context.Items.Remove(ChaveDaPartida);
            throw;
        }
    }

    public Task Entrar() => partidas.EntrarAsync(PartidaId, UsuarioId);

    public Task CancelarConvite() => Alterar((p, eu, agora) => p.CancelarConvite(eu, agora));

    public Task Jogar(string lance, int meioLance) => Alterar((p, eu, agora) => p.Jogar(eu, lance, meioLance, agora));

    public Task Desistir() => Alterar((p, eu, agora) => p.Desistir(eu, agora));

    public Task OferecerEmpate() => Alterar((p, eu, agora) => p.OferecerEmpate(eu, agora));

    public Task ResponderEmpate(bool aceita) => Alterar((p, eu, agora) => p.ResponderEmpate(eu, aceita, agora));

    public Task ReivindicarEmpate() => Alterar((p, eu, agora) => p.ReivindicarEmpate(eu, agora));

    /// <summary>Todos que acompanham recebem "frase", com a cor de quem disse.</summary>
    public Task Dizer(Frase frase) => partidas.DizerAsync(PartidaId, UsuarioId, frase);

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (PartidaAtual is { } id)
        {
            await partidas.DesconectarAsync(id, UsuarioId, Context.ConnectionId);
        }
    }

    private Task Alterar(Action<PartidaOnline, string, DateTimeOffset> acao)
    {
        string eu = UsuarioId;
        return partidas.AlterarAsync(PartidaId, (partida, agora) => acao(partida, eu, agora));
    }
}

/// <summary>
/// Leva ao jogador a mensagem das regras violadas; outros erros continuam ocultos e vão para o log.
/// O log do próprio SignalR fica desligado (appsettings.json), pois trataria toda recusa como falha.
/// </summary>
public sealed class FiltroDeErros(ILogger<FiltroDeErros> log) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext contexto,
        Func<HubInvocationContext, ValueTask<object?>> proximo)
    {
        try
        {
            return await proximo(contexto);
        }
        catch (XadrezException e)
        {
            throw new HubException(e.Message);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Falha em {Metodo}", contexto.HubMethodName);
            throw;
        }
    }
}
