using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Xadrez.Core;

namespace Xadrez.Servidor.Torneios;

/// <summary>
/// Aberto com a página de um torneio. Depois de Acompanhar, o cliente recebe "mudou", sem conteúdo,
/// quando deve buscar o torneio de novo, e "partida", com o id, quando a próxima dele começa.
/// </summary>
[Authorize]
public sealed class TorneioHub(Arena arena) : Hub
{
    private const string ChaveDoTorneio = "torneio";

    private string UsuarioId => Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task Acompanhar(int id)
    {
        if (!Context.Items.TryAdd(ChaveDoTorneio, id))
        {
            throw new XadrezException("Esta conexão já acompanha um torneio.");
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, Arena.Grupo(id));
        arena.Entrar(id, UsuarioId, Context.ConnectionId);
        if (Context.ConnectionAborted.IsCancellationRequested)
        {
            arena.Sair(id, UsuarioId, Context.ConnectionId);
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(ChaveDoTorneio, out object? id))
        {
            arena.Sair((int)id!, UsuarioId, Context.ConnectionId);
        }
        return Task.CompletedTask;
    }
}
