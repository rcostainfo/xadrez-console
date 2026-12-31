using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Dados;

namespace Xadrez.Servidor.Amigos;

/// <summary>
/// Canal aberto em qualquer página do site. O cliente recebe "amigos", sem conteúdo, quando deve
/// pedir de novo a lista de amigos, pedidos e desafios, e "mensagem" com cada mensagem que envia ou recebe.
/// </summary>
[Authorize]
public sealed class AvisosHub(Avisos avisos) : Hub
{
    private string UsuarioId => Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public override Task OnConnectedAsync() => avisos.EntrarAsync(UsuarioId, Context.ConnectionId);

    public override Task OnDisconnectedAsync(Exception? exception) => avisos.SairAsync(UsuarioId, Context.ConnectionId);
}

/// <summary>Sabe quem está com o site aberto e avisa das mudanças. Pressupõe um único processo de servidor.</summary>
public sealed class Avisos(IHubContext<AvisosHub> hub, IDbContextFactory<Banco> banco)
{
    private readonly Dictionary<string, HashSet<string>> _conexoes = [];
    private readonly Lock _trava = new();

    public bool Online(string usuarioId)
    {
        lock (_trava)
        {
            return _conexoes.ContainsKey(usuarioId);
        }
    }

    public Task EntrarAsync(string usuarioId, string conexaoId)
    {
        bool chegou;
        lock (_trava)
        {
            chegou = !_conexoes.TryGetValue(usuarioId, out HashSet<string>? conexoes);
            if (chegou)
            {
                _conexoes[usuarioId] = conexoes = [];
            }
            conexoes!.Add(conexaoId);
        }
        return chegou ? AvisarAmigosAsync(usuarioId) : Task.CompletedTask;
    }

    public Task SairAsync(string usuarioId, string conexaoId)
    {
        bool foi;
        lock (_trava)
        {
            foi = _conexoes.TryGetValue(usuarioId, out HashSet<string>? conexoes)
                && conexoes.Remove(conexaoId) && conexoes.Count == 0;
            if (foi)
            {
                _conexoes.Remove(usuarioId);
            }
        }
        return foi ? AvisarAmigosAsync(usuarioId) : Task.CompletedTask;
    }

    // Não espera o envio: um cliente lento não pode atrasar quem provocou a mudança.
    public void Avisar(params IReadOnlyList<string> usuarios) => _ = hub.Clients.Users(usuarios).SendAsync("amigos");

    /// <summary>Vai também para quem enviou, por causa das outras janelas dele.</summary>
    public void Entregar(MensagemPublica mensagem, string deId, string paraId) =>
        _ = hub.Clients.Users(deId, paraId).SendAsync("mensagem", mensagem);

    private async Task AvisarAmigosAsync(string usuarioId)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        List<string> amigos = await db.Amizades
            .Where(a => a.AceitaEm != null && (a.MenorId == usuarioId || a.MaiorId == usuarioId))
            .Select(a => a.MenorId == usuarioId ? a.MaiorId : a.MenorId)
            .ToListAsync();
        Avisar([.. amigos.Where(Online)]);
    }
}
