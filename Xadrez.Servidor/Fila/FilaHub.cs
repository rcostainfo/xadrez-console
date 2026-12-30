using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Xadrez.Servidor.Fila;

/// <summary>
/// Fila das partidas ranqueadas. Depois de Procurar, o cliente recebe "encontrada" (com o id da
/// partida), "substituida" (a mesma conta entrou por outra janela) ou "falhou".
/// </summary>
[Authorize]
public sealed class FilaHub(Emparelhador emparelhador) : Hub
{
    public Task Procurar(int minutos, int incremento) => emparelhador.ProcurarAsync(
        Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!, Context.ConnectionId,
        new Ritmo(minutos, incremento), Context.ConnectionAborted);

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        emparelhador.Sair(Context.ConnectionId);
        return Task.CompletedTask;
    }
}
