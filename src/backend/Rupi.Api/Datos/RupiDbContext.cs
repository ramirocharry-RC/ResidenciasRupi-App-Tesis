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
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<GrupoOperacionCaja> GruposOperacionCaja => Set<GrupoOperacionCaja>();
    public DbSet<OperacionCaja> OperacionesCaja => Set<OperacionCaja>();
    public DbSet<Moneda> Monedas => Set<Moneda>();
    public DbSet<CuentaBancaria> CuentasBancarias => Set<CuentaBancaria>();
    public DbSet<ImpuestoServicio> ImpuestosServicios => Set<ImpuestoServicio>();
    public DbSet<CargoImpuesto> CargosImpuestos => Set<CargoImpuesto>();
    public DbSet<CuotaMensual> CuotasMensuales => Set<CuotaMensual>();
    public DbSet<MovimientoCaja> MovimientosCaja => Set<MovimientoCaja>();
    public DbSet<AsientoCuentaResidente> AsientosCuentaResidente => Set<AsientoCuentaResidente>();
    public DbSet<AplicacionPago> AplicacionesPago => Set<AplicacionPago>();
    public DbSet<Habitacion> Habitaciones => Set<Habitacion>();
    public DbSet<Cama> Camas => Set<Cama>();
    public DbSet<AsignacionDeCama> AsignacionesDeCama => Set<AsignacionDeCama>();
    public DbSet<ReservaDeCama> Reservas => Set<ReservaDeCama>();
    public DbSet<Residente> Residentes => Set<Residente>();
    public DbSet<NotaResidente> NotasResidente => Set<NotaResidente>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Usuario>().ToTable("users");
        b.Entity<PermisoModulo>().ToTable("user_module_permissions");
        b.Entity<TokenRevocado>().ToTable("revoked_tokens").HasKey(x => x.Jti);
        b.Entity<TokenRevocado>().Property(x => x.ExpiresAt).HasColumnType("timestamp without time zone");
        b.Entity<UnidadDeNegocio>().ToTable("business_units");
        b.Entity<Empleado>().ToTable("employees");
        b.Entity<GrupoOperacionCaja>().ToTable("cash_operation_groups");
        b.Entity<OperacionCaja>().ToTable("cash_operations");
        b.Entity<Moneda>().ToTable("currencies");
        b.Entity<CuentaBancaria>().ToTable("bank_accounts");
        b.Entity<ImpuestoServicio>().ToTable("tax_services");
        b.Entity<CargoImpuesto>().ToTable("tax_service_charges");
        b.Entity<CuotaMensual>().ToTable("monthly_fees").Property(x => x.Amount).HasPrecision(12, 2);
        b.Entity<AplicacionPago>().ToTable("payment_applications").Property(x => x.AppliedAmount).HasPrecision(12, 2);
        b.Entity<MovimientoCaja>().ToTable("cash_movements").Property(x => x.Amount).HasPrecision(12, 2);
        b.Entity<MovimientoCaja>().Property(x => x.VoidedAt).HasColumnType("timestamp without time zone");
        b.Entity<AsientoCuentaResidente>().ToTable("resident_account_entries").Property(x => x.Amount).HasPrecision(12, 2);
        b.Entity<RegistroAuditoria>().ToTable("audit_log").Property(x => x.ActionAt).HasColumnType("timestamp without time zone");
        // HU14 habitaciones y camas
        b.Entity<Habitacion>().ToTable("rooms").HasMany(h => h.Camas).WithOne(c => c.Habitacion).HasForeignKey(c => c.RoomId);
        b.Entity<Cama>().ToTable("beds");
        b.Entity<AsignacionDeCama>().ToTable("bed_assignments");
        // HU06b residentes
        b.Entity<NotaResidente>().ToTable("resident_notes").Property(x => x.Amount).HasPrecision(12, 2);
        b.Entity<Residente>().ToTable("residents").Property(x => x.MonthlyFeeAmount).HasPrecision(12, 2);
        // HU06a reservas (Residente es la entidad de HU06b, Datos/Residentes.cs)
        b.Entity<ReservaDeCama>().ToTable("bed_reservations");
    }
}
