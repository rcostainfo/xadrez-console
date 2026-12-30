using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Xadrez.Servidor.Contas;
using Xadrez.Servidor.Partidas;
using Xadrez.Servidor.Ranking;

namespace Xadrez.Servidor.Dados;

public sealed class Banco(DbContextOptions<Banco> opcoes) : IdentityUserContext<Usuario>(opcoes)
{
    public DbSet<PartidaOnline> Partidas => Set<PartidaOnline>();
    public DbSet<Rating> Ratings => Set<Rating>();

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
            p.HasIndex(x => x.Status);
        });

        builder.Entity<Rating>(r =>
        {
            r.HasKey(x => new { x.UsuarioId, x.Categoria });
            r.Property(x => x.Categoria).HasConversion<string>().HasMaxLength(10);
            r.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
            r.HasIndex(x => new { x.Categoria, x.Valor });
        });
    }
}
