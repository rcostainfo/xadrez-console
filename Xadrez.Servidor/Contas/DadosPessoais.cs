using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Moderacao;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Contas;

/// <summary>Direitos da LGPD: receber uma cópia dos próprios dados e excluir a conta.</summary>
public sealed class DadosPessoais(IDbContextFactory<Banco> banco, GerenciadorDePartidas partidas, Avisos avisos,
    TimeProvider relogio)
{
    public async Task<object> ReunirAsync(string usuarioId)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        Usuario usuario = await db.Users.AsNoTracking().SingleAsync(u => u.Id == usuarioId);
        return new
        {
            Conta = new
            {
                Nome = usuario.UserName,
                usuario.Email,
                usuario.CriadoEm,
                usuario.SuspensoEm,
                usuario.MotivoDaSuspensao
            },
            Ratings = await db.Ratings.Where(r => r.UsuarioId == usuarioId)
                .Select(r => new { r.Categoria, r.Valor, r.Desvio, r.Vitorias, r.Empates, r.Derrotas, r.AtualizadoEm })
                .ToListAsync(),
            Partidas = await db.Partidas.Where(p => p.BrancasId == usuarioId || p.PretasId == usuarioId)
                .OrderBy(p => p.CriadaEm)
                .Select(p => new
                {
                    p.Id,
                    Brancas = p.Brancas!.UserName,
                    Pretas = p.Pretas!.UserName,
                    p.Lances,
                    p.Status,
                    p.Resultado,
                    p.Motivo,
                    p.Ranqueada,
                    p.CriadaEm,
                    p.TerminadaEm
                })
                .ToListAsync(),
            DenunciasFeitas = await db.Denuncias.Where(d => d.AutorId == usuarioId)
                .Select(d => new { d.PartidaId, d.Motivo, d.Detalhe, d.Trecho, d.CriadaEm })
                .ToListAsync(),
            Amizades = await db.Amizades.Where(a => a.MenorId == usuarioId || a.MaiorId == usuarioId)
                .Select(a => new
                {
                    Nome = (a.MenorId == usuarioId ? a.Maior : a.Menor).UserName,
                    PedidoMeu = a.AutorId == usuarioId,
                    a.CriadaEm,
                    a.AceitaEm
                })
                .ToListAsync(),
            Mensagens = await db.Mensagens.Where(m => m.AutorId == usuarioId || m.ParaId == usuarioId)
                .OrderBy(m => m.Id)
                .Select(m => new { De = m.Autor.UserName, Para = m.Para.UserName, m.Texto, m.EnviadaEm })
                .ToListAsync(),
            Torneios = await db.Inscricoes.Where(i => i.UsuarioId == usuarioId)
                .OrderBy(i => i.Torneio.ComecaEm)
                .Select(i => new { i.Torneio.Nome, i.Torneio.ComecaEm, InscritoEm = i.CriadaEm })
                .ToListAsync(),
            Bloqueados = await db.Bloqueios.Where(b => b.AutorId == usuarioId).Select(b => b.Bloqueado.UserName).ToListAsync(),
            RatingDeProblemas = await db.Treinos.Where(t => t.UsuarioId == usuarioId)
                .Select(t => new { t.Valor, t.Desvio, t.Acertos, t.Erros, t.AtualizadoEm })
                .SingleOrDefaultAsync(),
            ProblemasFeitos = await db.ProblemasFeitos.Where(f => f.UsuarioId == usuarioId)
                .OrderBy(f => f.FeitoEm)
                .Select(f => new { f.ProblemaId, f.Acertou, f.FeitoEm })
                .ToListAsync()
        };
    }

    /// <summary>Apaga os dados pessoais. As partidas ficam, com um nome aleatório no lugar do jogador.</summary>
    public async Task ExcluirAsync(string usuarioId)
    {
        await using Banco db = await banco.CreateDbContextAsync();
        var abertas = await db.Partidas
            .Where(p => (p.BrancasId == usuarioId || p.PretasId == usuarioId || p.ConvidadoId == usuarioId)
                && (p.Status == StatusDaPartida.EmAndamento || p.Status == StatusDaPartida.Aguardando))
            .Select(p => new { p.Id, p.Status })
            .ToListAsync();
        if (abertas.Any(p => p.Status == StatusDaPartida.EmAndamento))
        {
            throw new XadrezException("Termine sua partida em andamento antes de excluir a conta.");
        }
        foreach (var convite in abertas)
        {
            await partidas.AlterarAsync(convite.Id, (p, agora) => p.CancelarConvite(usuarioId, agora));
        }

        List<string> amigos = await db.Amizades.Where(a => a.MenorId == usuarioId || a.MaiorId == usuarioId)
            .Select(a => a.MenorId == usuarioId ? a.MaiorId : a.MenorId).ToListAsync();

        await using var transacao = await db.Database.BeginTransactionAsync();
        await db.Ratings.Where(r => r.UsuarioId == usuarioId).ExecuteDeleteAsync();
        await db.Amizades.Where(a => a.MenorId == usuarioId || a.MaiorId == usuarioId).ExecuteDeleteAsync();
        await db.Bloqueios.Where(b => b.AutorId == usuarioId || b.BloqueadoId == usuarioId).ExecuteDeleteAsync();
        await db.Treinos.Where(t => t.UsuarioId == usuarioId).ExecuteDeleteAsync();
        // Onde jogou, a inscrição fica com o nome aleatório: a classificação dos outros depende dela.
        await db.Inscricoes.Where(i => i.UsuarioId == usuarioId && !db.Partidas.Any(p => p.TorneioId == i.TorneioId
            && (p.BrancasId == usuarioId || p.PretasId == usuarioId))).ExecuteDeleteAsync();
        await db.ProblemasFeitos.Where(f => f.UsuarioId == usuarioId).ExecuteDeleteAsync();
        // O texto livre pode ter dados pessoais; a denúncia em si ainda interessa à moderação.
        await db.Denuncias.Where(d => d.AutorId == usuarioId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Detalhe, (string?)null));
        await db.Denuncias.Where(d => d.AutorId == usuarioId || d.AcusadoId == usuarioId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Trecho, (IReadOnlyList<FalaDenunciada>?)null));
        await db.Mensagens.Where(m => m.AutorId == usuarioId || m.ParaId == usuarioId).ExecuteDeleteAsync();

        string nome = Usuario.PrefixoDeExcluido + RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyz23456789", 11);
        DateTimeOffset agora = relogio.GetUtcNow();
        await db.Users.Where(u => u.Id == usuarioId).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.UserName, nome)
            .SetProperty(u => u.NormalizedUserName, nome.ToUpperInvariant())
            .SetProperty(u => u.Email, (string?)null)
            .SetProperty(u => u.NormalizedEmail, (string?)null)
            .SetProperty(u => u.EmailConfirmed, false)
            .SetProperty(u => u.PasswordHash, (string?)null)
            .SetProperty(u => u.SecurityStamp, Guid.NewGuid().ToString())
            .SetProperty(u => u.Moderador, false)
            .SetProperty(u => u.MotivoDaSuspensao, (string?)null)
            .SetProperty(u => u.ExcluidoEm, agora));
        await transacao.CommitAsync();
        avisos.Avisar(amigos);
    }
}
