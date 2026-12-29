using Api.DTOs;
using Api.Models;
using Api.Services;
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
    public DbSet<Centro> Centros => Set<Centro>();
    public DbSet<Sede> Sedes => Set<Sede>();
    public DbSet<MiembroCentro> MiembrosCentros => Set<MiembroCentro>();
    public DbSet<InvitacionCentro> InvitacionesCentros => Set<InvitacionCentro>();
    public DbSet<PlanEstudio> PlanesEstudio => Set<PlanEstudio>();
    public DbSet<MateriaPlan> MateriasPlanes => Set<MateriaPlan>();
    public DbSet<Material> Materiales => Set<Material>();
    public DbSet<DecisionMaterial> DecisionesMateriales => Set<DecisionMaterial>();
    public DbSet<PedidoArchivo> PedidosArchivos => Set<PedidoArchivo>();

    /// <summary>Carreras asignadas al usuario una por una, o por ser parte de un centro activo que las tiene a cargo.</summary>
    public IQueryable<Carrera> CarrerasQueAdministra(Guid usuarioId) =>
        Carreras.Where(c => AdministradoresCarreras.Any(ac => ac.UsuarioId == usuarioId && ac.CarreraId == c.Id)
            || c.Centros.Any(x => x.Activo && x.Miembros.Any(m => m.UsuarioId == usuarioId)));

    /// <summary>Carreras a cargo de un centro activo donde el usuario es presidencia o vicepresidencia.</summary>
    public IQueryable<Carrera> CarrerasQueConduce(Guid usuarioId) =>
        Carreras.Where(c => c.Centros.Any(x => x.Activo
            && x.Miembros.Any(m => m.UsuarioId == usuarioId && m.Cargo != Cargos.Miembro)));

    /// <summary>Lo archivado que alguien espera poder abrir completo.</summary>
    public IQueryable<Material> MaterialesPedidos =>
        Materiales.Where(m => m.Estado == EstadosMaterial.Aprobado && m.EnArchivo && !m.EnPublicados && m.Pedidos.Any());

    /// <summary>Lo que pidió el usuario y ya se puede abrir completo.</summary>
    public IQueryable<PedidoArchivo> PedidosListos(Guid usuarioId) =>
        PedidosArchivos.Where(p => p.UsuarioId == usuarioId
            && p.Material.Estado == EstadosMaterial.Aprobado
            && p.Material.EnPublicados);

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

        builder.Entity<PlanEstudio>(entity =>
        {
            entity.HasKey(p => new { p.CarreraId, p.Numero });
            entity.Property(p => p.Numero).HasMaxLength(ValidadorPlan.LargoNumero);
            entity.Property(p => p.PlanAnterior).HasMaxLength(ValidadorPlan.LargoNumero);
            entity.Property(p => p.Fuente).HasMaxLength(ValidadorPlan.LargoFuente);

            entity.HasOne(p => p.Carrera)
                .WithMany(c => c.Planes)
                .HasForeignKey(p => p.CarreraId)
                .OnDelete(DeleteBehavior.Restrict);

            // Un solo plan vigente por carrera.
            entity.HasIndex(p => p.CarreraId)
                .IsUnique()
                .HasFilter("\"Vigente\"");
        });

        builder.Entity<MateriaPlan>(entity =>
        {
            entity.ToTable("MateriasPlanes");
            entity.HasKey(m => new { m.CarreraId, m.PlanNumero, m.Codigo });
            entity.Property(m => m.Codigo).HasMaxLength(ValidadorPlan.LargoCodigo);
            entity.Property(m => m.Nombre).HasMaxLength(ValidadorPlan.LargoNombre);
            entity.Property(m => m.Icono).HasMaxLength(ValidadorPlan.LargoIcono);
            entity.Property(m => m.Requisito).HasMaxLength(ValidadorPlan.LargoRequisito);
            entity.Property(m => m.AclaracionEquivalencias).HasMaxLength(ValidadorPlan.LargoAclaracion);

            entity.HasOne(m => m.Plan)
                .WithMany(p => p.Materias)
                .HasForeignKey(m => new { m.CarreraId, m.PlanNumero })
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Sede>(entity =>
        {
            entity.Property(s => s.Id).HasMaxLength(64);
            entity.Property(s => s.Nombre).HasMaxLength(200);
            entity.Property(s => s.Direccion).HasMaxLength(300);
        });

        builder.Entity<Centro>(entity =>
        {
            entity.Property(c => c.Id).HasMaxLength(64);
            entity.Property(c => c.Nombre).HasMaxLength(200);

            entity.HasMany(c => c.Sedes)
                .WithMany()
                .UsingEntity(
                    "CentrosSedes",
                    r => r.HasOne(typeof(Sede)).WithMany().HasForeignKey("SedeId").OnDelete(DeleteBehavior.Restrict),
                    l => l.HasOne(typeof(Centro)).WithMany().HasForeignKey("CentroId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasKey("CentroId", "SedeId"));

            entity.HasMany(c => c.Carreras)
                .WithMany(c => c.Centros)
                .UsingEntity(
                    "CentrosCarreras",
                    r => r.HasOne(typeof(Carrera)).WithMany().HasForeignKey("CarreraId").OnDelete(DeleteBehavior.Restrict),
                    l => l.HasOne(typeof(Centro)).WithMany().HasForeignKey("CentroId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasKey("CentroId", "CarreraId"));
        });

        builder.Entity<MiembroCentro>(entity =>
        {
            entity.HasKey(m => new { m.CentroId, m.UsuarioId });
            entity.Property(m => m.Cargo).HasMaxLength(20);

            entity.HasOne(m => m.Centro)
                .WithMany(c => c.Miembros)
                .HasForeignKey(m => m.CentroId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.Usuario)
                .WithMany(u => u.Centros)
                .HasForeignKey(m => m.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            // Una sola presidencia y una sola vicepresidencia por centro.
            entity.HasIndex(m => new { m.CentroId, m.Cargo })
                .IsUnique()
                .HasFilter($"\"Cargo\" <> '{Cargos.Miembro}'");
        });

        builder.Entity<CarreraCursada>(entity =>
        {
            entity.HasKey(cc => new { cc.UsuarioId, cc.CarreraId });
            entity.Property(cc => cc.PlanNumero).HasMaxLength(ValidadorPlan.LargoNumero);

            entity.HasOne(cc => cc.Usuario)
                .WithMany(u => u.CarrerasCursadas)
                .HasForeignKey(cc => cc.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(cc => cc.Carrera)
                .WithMany()
                .HasForeignKey(cc => cc.CarreraId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InvitacionCentro>(entity =>
        {
            entity.HasKey(i => new { i.CentroId, i.UsuarioId });
            entity.Property(i => i.Cargo).HasMaxLength(20);

            entity.HasOne(i => i.Centro)
                .WithMany()
                .HasForeignKey(i => i.CentroId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.Usuario)
                .WithMany()
                .HasForeignKey(i => i.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(i => new { i.CentroId, i.Cargo })
                .IsUnique()
                .HasFilter($"\"Cargo\" <> '{Cargos.Miembro}'");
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

        builder.Entity<Material>(entity =>
        {
            entity.Property(m => m.PlanNumero).HasMaxLength(ValidadorPlan.LargoNumero);
            entity.Property(m => m.MateriaCodigo).HasMaxLength(ValidadorPlan.LargoCodigo);
            entity.Property(m => m.HashOriginal).HasMaxLength(64);
            entity.Property(m => m.HashArchivo).HasMaxLength(64);
            entity.Property(m => m.Estado).HasMaxLength(20);
            entity.Property(m => m.Tipo).HasMaxLength(20);
            entity.Property(m => m.Titulo).HasMaxLength(MaterialDto.LargoTitulo);
            entity.Property(m => m.Carpeta).HasMaxLength(MaterialDto.LargoCarpeta);
            entity.Property(m => m.MotivoRechazo).HasMaxLength(MaterialDto.LargoMotivo);
            entity.Property(m => m.Version).IsRowVersion();

            entity.HasOne(m => m.Carrera)
                .WithMany()
                .HasForeignKey(m => m.CarreraId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.SubidoPor)
                .WithMany()
                .HasForeignKey(m => m.SubidoPorId)
                .OnDelete(DeleteBehavior.SetNull);

            // Un mismo archivo se guarda una sola vez, aunque dos personas lo suban a la vez.
            entity.HasIndex(m => m.HashOriginal).IsUnique();
            entity.HasIndex(m => m.HashArchivo);
            entity.HasIndex(m => new { m.CarreraId, m.MateriaCodigo });
            entity.HasIndex(m => m.Estado);
        });

        builder.Entity<PedidoArchivo>(entity =>
        {
            entity.HasKey(p => new { p.MaterialId, p.UsuarioId });

            entity.HasOne(p => p.Material)
                .WithMany(m => m.Pedidos)
                .HasForeignKey(p => p.MaterialId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.Usuario)
                .WithMany()
                .HasForeignKey(p => p.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(p => p.UsuarioId);
        });

        builder.Entity<DecisionMaterial>(entity =>
        {
            entity.Property(d => d.Accion).HasMaxLength(20);
            entity.Property(d => d.Motivo).HasMaxLength(MaterialDto.LargoMotivo);

            entity.HasOne(d => d.Material)
                .WithMany(m => m.Decisiones)
                .HasForeignKey(d => d.MaterialId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Usuario)
                .WithMany()
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
