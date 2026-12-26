using Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AdministradorCarrera> AdministradoresCarreras => Set<AdministradorCarrera>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Usuario>(entity =>
        {
            entity.Property(u => u.CreadoEn)
                .HasDefaultValueSql("now()");
        });

        builder.Entity<AdministradorCarrera>(entity =>
        {
            entity.HasKey(ac => new { ac.UsuarioId, ac.CarreraId });

            entity.Property(ac => ac.CarreraId)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(ac => ac.AsignadoEn)
                .HasDefaultValueSql("now()");

            entity.HasOne(ac => ac.Usuario)
                .WithMany(u => u.CarrerasAdministradas)
                .HasForeignKey(ac => ac.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(ac => ac.CarreraId);
        });
    }
}
