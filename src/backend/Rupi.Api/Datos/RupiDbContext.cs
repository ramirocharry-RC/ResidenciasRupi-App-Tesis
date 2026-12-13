using Microsoft.EntityFrameworkCore;

namespace Rupi.Api.Datos;

/// <summary>Nombres de tablas y columnas como en src/db/schema.sql (snake_case).</summary>
public class RupiDbContext(DbContextOptions<RupiDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<PermisoModulo> Permisos => Set<PermisoModulo>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();
    public DbSet<TokenRevocado> TokensRevocados => Set<TokenRevocado>();
    public DbSet<UnidadDeNegocio> Unidades => Set<UnidadDeNegocio>();
    public DbSet<ImpuestoServicio> ImpuestosServicios => Set<ImpuestoServicio>();
    public DbSet<CargoImpuesto> CargosImpuestos => Set<CargoImpuesto>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Usuario>().ToTable("users");
        b.Entity<PermisoModulo>().ToTable("user_module_permissions");
        b.Entity<TokenRevocado>().ToTable("revoked_tokens").HasKey(x => x.Jti);
        b.Entity<TokenRevocado>().Property(x => x.ExpiresAt).HasColumnType("timestamp without time zone");
        b.Entity<UnidadDeNegocio>().ToTable("business_units");
        b.Entity<ImpuestoServicio>().ToTable("tax_services");
        b.Entity<CargoImpuesto>().ToTable("tax_service_charges");
        b.Entity<RegistroAuditoria>().ToTable("audit_log").Property(x => x.ActionAt).HasColumnType("timestamp without time zone");
    }
}
