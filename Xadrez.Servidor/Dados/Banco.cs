using System.Text.Json;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Moderacao;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Problemas;
using Xadrez.Servidor.Ranking;
using Xadrez.Servidor.Torneios;

namespace Xadrez.Servidor.Dados;

public sealed class Banco(DbContextOptions<Banco> opcoes) : IdentityUserContext<Usuario>(opcoes)
{
    public DbSet<PartidaOnline> Partidas => Set<PartidaOnline>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Denuncia> Denuncias => Set<Denuncia>();
    public DbSet<Analise> Analises => Set<Analise>();
    public DbSet<Amizade> Amizades => Set<Amizade>();
    public DbSet<Bloqueio> Bloqueios => Set<Bloqueio>();
    public DbSet<Mensagem> Mensagens => Set<Mensagem>();
    public DbSet<Torneio> Torneios => Set<Torneio>();
    public DbSet<Inscricao> Inscricoes => Set<Inscricao>();
    public DbSet<Problema> Problemas => Set<Problema>();
    public DbSet<Treino> Treinos => Set<Treino>();
    public DbSet<ProblemaFeito> ProblemasFeitos => Set<ProblemaFeito>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<PartidaOnline>(p =>
        {
            p.Property(x => x.Id).HasMaxLength(12);
            p.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            p.Property(x => x.Resultado).HasConversion<string>().HasMaxLength(20);
            p.Property(x => x.Motivo).HasConversion<string>().HasMaxLength(30);
            p.Property(x => x.OfertaDeEmpate).HasConversion<string>().HasMaxLength(10);
            p.Ignore(x => x.ListaDeLances);
            p.HasOne(x => x.Brancas).WithMany().HasForeignKey(x => x.BrancasId).OnDelete(DeleteBehavior.Restrict);
            p.HasOne(x => x.Pretas).WithMany().HasForeignKey(x => x.PretasId).OnDelete(DeleteBehavior.Restrict);
            p.HasOne(x => x.Convidado).WithMany().HasForeignKey(x => x.ConvidadoId).OnDelete(DeleteBehavior.Restrict);
            p.HasOne<Torneio>().WithMany().HasForeignKey(x => x.TorneioId).OnDelete(DeleteBehavior.Restrict);
            p.HasIndex(x => x.Status);
        });

        builder.Entity<Rating>(r =>
        {
            r.HasKey(x => new { x.UsuarioId, x.Categoria });
            r.Property(x => x.Categoria).HasConversion<string>().HasMaxLength(10);
            r.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
            r.HasIndex(x => new { x.Categoria, x.Valor });
        });

        builder.Entity<Usuario>().Property(u => u.MotivoDaSuspensao).HasMaxLength(200);

        builder.Entity<Denuncia>(d =>
        {
            d.Property(x => x.Motivo).HasConversion<string>().HasMaxLength(20);
            d.Property(x => x.Detalhe).HasMaxLength(Denuncia.TamanhoDoDetalhe);
            d.Property(x => x.Trecho).HasConversion(
                t => JsonSerializer.Serialize(t, JsonSerializerOptions.Default),
                t => JsonSerializer.Deserialize<IReadOnlyList<FalaDenunciada>>(t, JsonSerializerOptions.Default));
            d.HasOne(x => x.Partida).WithMany().HasForeignKey(x => x.PartidaId);
            d.HasOne(x => x.Autor).WithMany().HasForeignKey(x => x.AutorId);
            d.HasOne(x => x.Acusado).WithMany().HasForeignKey(x => x.AcusadoId);
            d.HasIndex(x => new { x.AutorId, x.PartidaId }).IsUnique();
        });

        builder.Entity<Analise>(a =>
        {
            a.HasKey(x => x.PartidaId);
            a.HasOne<PartidaOnline>().WithOne().HasForeignKey<Analise>(x => x.PartidaId);
        });

        builder.Entity<Amizade>(a =>
        {
            a.HasKey(x => new { x.MenorId, x.MaiorId });
            a.HasOne(x => x.Menor).WithMany().HasForeignKey(x => x.MenorId);
            a.HasOne(x => x.Maior).WithMany().HasForeignKey(x => x.MaiorId);
        });

        builder.Entity<Bloqueio>(b =>
        {
            b.HasKey(x => new { x.AutorId, x.BloqueadoId });
            b.HasOne<Usuario>().WithMany().HasForeignKey(x => x.AutorId);
            b.HasOne(x => x.Bloqueado).WithMany().HasForeignKey(x => x.BloqueadoId);
        });

        builder.Entity<Mensagem>(m =>
        {
            m.Property(x => x.Texto).HasMaxLength(Mensagem.Tamanho);
            m.HasOne(x => x.Autor).WithMany().HasForeignKey(x => x.AutorId);
            m.HasOne(x => x.Para).WithMany().HasForeignKey(x => x.ParaId);
            m.HasIndex(x => new { x.AutorId, x.ParaId, x.Id });
            m.HasIndex(x => new { x.AutorId, x.EnviadaEm });
            m.HasIndex(x => x.ParaId).HasFilter("NOT \"Lida\"");
        });

        builder.Entity<Torneio>(t =>
        {
            t.Property(x => x.Nome).HasMaxLength(Torneio.TamanhoDoNome);
            t.HasIndex(x => x.TerminaEm);
        });

        builder.Entity<Inscricao>(i =>
        {
            i.HasKey(x => new { x.TorneioId, x.UsuarioId });
            i.HasOne(x => x.Torneio).WithMany().HasForeignKey(x => x.TorneioId);
            i.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        builder.Entity<Problema>(p =>
        {
            p.Property(x => x.Id).HasMaxLength(10);
            p.Property(x => x.Fen).HasMaxLength(100);
        });

        builder.Entity<Treino>(t =>
        {
            t.HasKey(x => x.UsuarioId);
            t.HasOne<Usuario>().WithOne().HasForeignKey<Treino>(x => x.UsuarioId);
            t.HasOne(x => x.Problema).WithMany().HasForeignKey(x => x.ProblemaId);
        });

        builder.Entity<ProblemaFeito>(f =>
        {
            f.HasKey(x => new { x.UsuarioId, x.ProblemaId });
            f.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId);
            f.HasOne<Problema>().WithMany().HasForeignKey(x => x.ProblemaId);
        });
    }
}
