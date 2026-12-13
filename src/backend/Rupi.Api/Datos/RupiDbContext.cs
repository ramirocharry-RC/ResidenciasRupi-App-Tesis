using Microsoft.EntityFrameworkCore;

namespace Rupi.Api.Datos;

/// <summary>Nombres de tablas y columnas como en src/db/schema.sql (snake_case).</summary>
public class RupiDbContext(DbContextOptions<RupiDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<PermisoModulo> Permisos => Set<PermisoModulo>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Usuario>().ToTable("users");
        b.Entity<PermisoModulo>().ToTable("user_module_permissions");
        b.Entity<RegistroAuditoria>().ToTable("audit_log").Property(x => x.ActionAt).HasColumnType("timestamp without time zone");
    }
}
