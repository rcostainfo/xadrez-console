using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Dados;

namespace Xadrez.Servidor.Amigos;

public sealed record NovaMensagem(string? Texto);

public sealed record MensagemPublica(long Id, string De, string Para, string Texto, DateTimeOffset EnviadaEm);

/// <summary>
/// Conversas entre amigos. Desfeita a amizade, a conversa some para os dois, mas volta se eles
/// voltarem a ser amigos.
/// </summary>
public static class ConversasEndpoints
{
    private const int PorPagina = 50;
    private const int PorMinuto = 20;

    public static void MapearConversas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conversas/{nome}").RequireAuthorization().ComRecusas();

        // As mais recentes antes da indicada, em ordem de envio.
        grupo.MapGet("/", async (string nome, long? antes, ClaimsPrincipal eu, Banco db) =>
        {
            string meuId = AmigosEndpoints.MeuId(eu);
            Usuario amigo = await AmigoAsync(db, meuId, nome);
            List<MensagemPublica> pagina = await db.Mensagens.Entre(meuId, amigo.Id)
                .Where(m => antes == null || m.Id < antes)
                .OrderByDescending(m => m.Id)
                .Take(PorPagina)
                .Select(m => new MensagemPublica(m.Id, m.Autor.UserName!, m.Para.UserName!, m.Texto, m.EnviadaEm))
                .ToListAsync();
            pagina.Reverse();
            return pagina;
        });

        grupo.MapPost("/", async (string nome, NovaMensagem nova, ClaimsPrincipal eu, Banco db, Avisos avisos, TimeProvider relogio) =>
        {
            string texto = new string([.. (nova.Texto ?? "").Where(c => c == '\n' || !char.IsControl(c))]).Trim();
            if (texto.Length is 0 or > Mensagem.Tamanho)
            {
                throw new XadrezException($"Escreva de 1 a {Mensagem.Tamanho} caracteres.");
            }
            string meuId = AmigosEndpoints.MeuId(eu);
            Usuario remetente = await db.Users.AsNoTracking().SingleAsync(u => u.Id == meuId);
            remetente.ExigirLiberado();
            Usuario amigo = await AmigoAsync(db, meuId, nome);
            DateTimeOffset agora = relogio.GetUtcNow();
            DateTimeOffset limite = agora - TimeSpan.FromMinutes(1);
            if (await db.Mensagens.CountAsync(m => m.AutorId == meuId && m.EnviadaEm > limite) >= PorMinuto)
            {
                throw new XadrezException("Você está mandando mensagens rápido demais. Espere um pouco.");
            }

            var mensagem = new Mensagem { AutorId = meuId, ParaId = amigo.Id, Texto = texto, EnviadaEm = agora };
            db.Mensagens.Add(mensagem);
            await db.SaveChangesAsync();
            var publica = new MensagemPublica(mensagem.Id, remetente.UserName!, amigo.UserName!, texto, agora);
            avisos.Entregar(publica, meuId, amigo.Id);
            return publica;
        });

        grupo.MapPost("/lida", async (string nome, ClaimsPrincipal eu, Banco db, Avisos avisos) =>
        {
            string meuId = AmigosEndpoints.MeuId(eu);
            Usuario amigo = await AmigoAsync(db, meuId, nome);
            int lidas = await db.Mensagens.Where(m => m.AutorId == amigo.Id && m.ParaId == meuId && !m.Lida)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Lida, true));
            if (lidas > 0)
            {
                avisos.Avisar(meuId);
            }
            return Results.NoContent();
        });
    }

    public static IQueryable<Mensagem> Entre(this IQueryable<Mensagem> mensagens, string a, string b) =>
        mensagens.Where(m => (m.AutorId == a && m.ParaId == b) || (m.AutorId == b && m.ParaId == a));

    private static async Task<Usuario> AmigoAsync(Banco db, string meuId, string nome)
    {
        Usuario outro = await AmigosEndpoints.BuscarAsync(db, nome);
        return await AmigosEndpoints.AmizadeAsync(db, meuId, outro.Id) is { AceitaEm: not null }
            ? outro
            : throw new XadrezException("Só dá para conversar com quem é seu amigo.");
    }
}
