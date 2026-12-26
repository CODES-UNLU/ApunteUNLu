using Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AdministradorCarrera> AdministradoresCarreras => Set<AdministradorCarrera>();
    public DbSet<Carrera> Carreras => Set<Carrera>();
    public DbSet<CarreraCursada> CarrerasCursadas => Set<CarreraCursada>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Usuario>(entity =>
        {
            entity.Property(u => u.CreadoEn)
                .HasDefaultValueSql("now()");
        });

        builder.Entity<Carrera>(entity =>
        {
            entity.Property(c => c.Id).HasMaxLength(64);
            entity.Property(c => c.Nombre).HasMaxLength(200);
            entity.Property(c => c.Corto).HasMaxLength(60);
            entity.Property(c => c.Tipo).HasMaxLength(60);
        });

        builder.Entity<CarreraCursada>(entity =>
        {
            entity.HasKey(cc => new { cc.UsuarioId, cc.CarreraId });

            entity.HasOne(cc => cc.Usuario)
                .WithMany(u => u.CarrerasCursadas)
                .HasForeignKey(cc => cc.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(cc => cc.Carrera)
                .WithMany()
                .HasForeignKey(cc => cc.CarreraId)
                .OnDelete(DeleteBehavior.Restrict);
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

            entity.HasOne(ac => ac.Carrera)
                .WithMany()
                .HasForeignKey(ac => ac.CarreraId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(ac => ac.CarreraId);
        });
    }
}
