using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

public record ImpuestoServicioDto(int Id, int BusinessUnitId, string BusinessUnitName, string Name, string ServiceType, bool IsActive);
public record ParaPagarDto(int Id, int TaxServiceId, string Name, string ServiceType, int BusinessUnitId, string BusinessUnitName,
    DateOnly Period, DateOnly DueDate, decimal Amount);
public record MovimientoCuentaDto(int ChargeId, DateOnly Fecha, string Tipo, string Concepto, decimal Importe, decimal Saldo);
public record CuentaCorrienteDto(int Id, string Name, string ServiceType, int BusinessUnitId, string BusinessUnitName, bool IsActive,
    decimal Saldo, List<MovimientoCuentaDto> Movimientos);

/// <summary>HU09a (alta e inactivación de impuestos y servicios), HU09b (carga de un período) y HU09d ("Para pagar" y
/// cuenta corriente) y HU09c (pagar un cargo). Un cargo está pendiente mientras paid_date sea nulo.</summary>
public class ImpuestoService(RupiDbContext db, CajaService caja)
{
    private static readonly NumberFormatInfo FormatoPesos = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    /// <summary>"el servicio Luz" / "el impuesto X", para los carteles.</summary>
    private static string Rotulo(ImpuestoServicio s) => $"el {s.ServiceType} {s.Name}";

    private static string Mayuscula(string s) => char.ToUpper(s[0]) + s[1..];

    private static string Mes(DateOnly periodo) => periodo.ToString("MM/yyyy", CultureInfo.InvariantCulture);

    private static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    private static string Pesos(decimal importe) => "$ " + importe.ToString("#,##0.00", FormatoPesos);

    public async Task<ListaPaginada<ImpuestoServicioDto>> Listar(bool incluirInactivos, int pagina, int tamano)
    {
        var consulta = from s in db.ImpuestosServicios.AsNoTracking()
                       join u in db.Unidades.AsNoTracking() on s.BusinessUnitId equals u.Id
                       where incluirInactivos || s.IsActive
                       orderby u.Name, s.Name, s.Id
                       select new ImpuestoServicioDto(s.Id, s.BusinessUnitId, u.Name, s.Name, s.ServiceType, s.IsActive);
        var total = await consulta.CountAsync();
        var items = await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return new ListaPaginada<ImpuestoServicioDto>(items, total, pagina, tamano);
    }

    public async Task<Resultado> Crear(int actorId, int unidadId, string nombre, string tipo)
    {
        nombre = nombre.Trim();
        await using var tx = await db.Database.BeginTransactionAsync();
        // La base no tiene índice único (schema.sql): se serializan las altas, así dos "Guardar" simultáneos no duplican.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext('tax_services.name'))");

        var unidad = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(u => u.Id == unidadId && u.IsActive);
        if (unidad is null)
            return Invalido("businessUnitId", "La unidad de gestión no existe o está inactiva");

        // Repetido (Deducido): mismo nombre en la misma unidad de gestión, sin distinguir mayúsculas ni espacios de los bordes,
        // contra los activos. En otra residencia el mismo nombre no es repetido (cada una paga su propia luz).
        var buscado = nombre.ToLower();
        if (await db.ImpuestosServicios.AnyAsync(s => s.BusinessUnitId == unidadId && s.IsActive && s.Name.Trim().ToLower() == buscado))
            return new Resultado(409, new { mensaje = $"{nombre} ya existe en {unidad.Name}" });

        var s = new ImpuestoServicio { BusinessUnitId = unidadId, Name = nombre, ServiceType = tipo, IsActive = true };
        db.ImpuestosServicios.Add(s);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", "tax_services", s.Id, unidadId,
            new { name = s.Name, service_type = s.ServiceType, business_unit_id = unidadId, is_active = true });
        await tx.CommitAsync();
        return new Resultado(201, new { id = s.Id, mensaje = $"Se agregó {Rotulo(s)} en {unidad.Name}" });
    }

    /// <summary>"Borrar" un impuesto o servicio: se inactiva, no se borra. Con movimientos (cargas) se rechaza (HU09a CA3).</summary>
    public async Task<Resultado> Inactivar(int actorId, int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // FOR UPDATE: una carga simultánea espera, y dos bajas simultáneas no escriben dos filas de auditoría.
        var s = await db.ImpuestosServicios.FromSqlInterpolated($"SELECT * FROM tax_services WHERE id = {id} FOR UPDATE").FirstOrDefaultAsync();
        if (s is null) return NoExiste();
        if (!s.IsActive) return new Resultado(409, new { mensaje = $"{Mayuscula(Rotulo(s))} ya está inactivo" });

        var movimientos = await db.CargosImpuestos.CountAsync(c => c.TaxServiceId == id);
        if (movimientos > 0)
            return new Resultado(409, new
            {
                mensaje = $"{Mayuscula(Rotulo(s))} tiene movimientos en su cuenta corriente: no se puede quitar",
                movimientos
            });

        s.IsActive = false;
        await db.SaveChangesAsync();
        await Auditar(actorId, "inactivar", "tax_services", s.Id, s.BusinessUnitId,
            new { antes = new { is_active = true }, despues = new { is_active = false } });
        await tx.CommitAsync();
        return new Resultado(200, new { mensaje = $"Se quitó {Rotulo(s)} (queda inactivo, no se borra)" });
    }

    /// <summary>HU09b: un cargo por período (el mes); importe cero solo con confirmación.</summary>
    public async Task<Resultado> Cargar(int actorId, int servicioId, DateOnly periodo, DateOnly vence, decimal importe, bool confirmarImporteCero)
    {
        // El período es un mes: se guarda como su primer día (como monthly_fees.period). Deducido.
        periodo = new DateOnly(periodo.Year, periodo.Month, 1);
        await using var tx = await db.Database.BeginTransactionAsync();
        // FOR UPDATE sobre el servicio: dos cargas simultáneas del mismo período no quedan duplicadas.
        var s = await db.ImpuestosServicios.FromSqlInterpolated($"SELECT * FROM tax_services WHERE id = {servicioId} FOR UPDATE").FirstOrDefaultAsync();
        if (s is null) return NoExiste();
        if (!s.IsActive) return new Resultado(409, new { mensaje = $"{Mayuscula(Rotulo(s))} está inactivo: no se le pueden cargar períodos" });

        if (await db.CargosImpuestos.AnyAsync(c => c.TaxServiceId == servicioId && c.Period == periodo))
            return new Resultado(409, new { mensaje = $"El período {Mes(periodo)} de {s.Name} ya está cargado" });

        if (importe == 0 && !confirmarImporteCero)
            return new Resultado(409, new
            {
                mensaje = $"El importe de {s.Name} {Mes(periodo)} es cero. Confirmá si querés cargarlo igual",
                requiereConfirmacion = true
            });

        var c = new CargoImpuesto { TaxServiceId = servicioId, Period = periodo, DueDate = vence, Amount = importe };
        db.CargosImpuestos.Add(c);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", "tax_service_charges", c.Id, s.BusinessUnitId,
            new { tax_service_id = servicioId, period = periodo, due_date = vence, amount = importe });
        await tx.CommitAsync();
        return new Resultado(201, new { id = c.Id, mensaje = $"Se cargó {s.Name} {Mes(periodo)} por {Pesos(importe)} (vence {Fecha(vence)})" });
    }

    /// <summary>HU09c: paga un cargo. En una sola transacción crea el egreso de caja por el total pagado y cierra el cargo (cash_movement_id, paid_amount, paid_date).
    /// No hay pago parcial; lo que excede el importe es interés y queda en el propio cargo (paid_amount − amount): un gasto de la empresa, no de un residente.</summary>
    public async Task<Resultado> Pagar(int actorId, int cargoId, PagarCargoRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // FOR UPDATE: dos pagos simultáneos del mismo cargo no crean dos egresos.
        var c = await db.CargosImpuestos.FromSqlInterpolated($"SELECT * FROM tax_service_charges WHERE id = {cargoId} FOR UPDATE").FirstOrDefaultAsync();
        if (c is null) return new Resultado(404, new { mensaje = "El cargo no existe" });
        var s = await db.ImpuestosServicios.AsNoTracking().FirstAsync(x => x.Id == c.TaxServiceId);
        if (c.PaidDate is not null) return new Resultado(409, new { mensaje = $"El período {Mes(c.Period)} de {s.Name} ya está pagado" });
        var importe = p.Amount!.Value;
        if (importe < c.Amount)
            return new Resultado(409, new { mensaje = $"El pago no puede ser menor al importe del cargo ({Pesos(c.Amount)}): no se admite pago parcial" });

        var concepto = string.IsNullOrWhiteSpace(p.Observations) ? $"Pago {s.Name} {Mes(c.Period)}" : p.Observations.Trim();
        var (error, mov) = await caja.RegistrarEgresoDeImpuesto(actorId, new MovimientoCajaRequest(
            p.BusinessUnitId, p.CashOperationId, p.CurrencyId, p.PaymentDate, importe, p.BankAccountId, p.ReceiptNumber, p.PaidTo, concepto, null));
        if (error is not null) return error;   // sin confirmar: la transacción se deshace y no queda nada a medias

        var interes = importe - c.Amount;
        c.CashMovementId = mov!.Id;
        c.PaidAmount = importe;
        c.PaidDate = p.PaymentDate;
        await db.SaveChangesAsync();
        await Auditar(actorId, "pagar", "tax_service_charges", c.Id, mov.BusinessUnitId,
            new { cash_movement_id = mov.Id, amount = c.Amount, paid_amount = importe, interest = interes, paid_date = p.PaymentDate });
        await tx.CommitAsync();
        var mensaje = $"Se pagó {s.Name} {Mes(c.Period)} por {Pesos(importe)}" + (interes > 0 ? $" (incluye {Pesos(interes)} de interés)" : "");
        return new Resultado(200, new { id = mov.Id, chargeId = c.Id, interest = interes, mensaje });
    }

    /// <summary>HU09d CA1: cargos pendientes (sin pago) ordenados por vencimiento.</summary>
    public async Task<ListaPaginada<ParaPagarDto>> ParaPagar(int pagina, int tamano)
    {
        var consulta = from c in db.CargosImpuestos.AsNoTracking()
                       join s in db.ImpuestosServicios.AsNoTracking() on c.TaxServiceId equals s.Id
                       join u in db.Unidades.AsNoTracking() on s.BusinessUnitId equals u.Id
                       where c.PaidDate == null
                       orderby c.DueDate, c.Id
                       select new ParaPagarDto(c.Id, s.Id, s.Name, s.ServiceType, u.Id, u.Name, c.Period, c.DueDate, c.Amount);
        var total = await consulta.CountAsync();
        var items = await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return new ListaPaginada<ParaPagarDto>(items, total, pagina, tamano);
    }

    /// <summary>HU09d CA2 y CA3: cargas y pagos del servicio con saldo acumulado (cargas menos pagos).
    /// Si el pago supera la carga, el excedente figura como interés (HU09c, PDF p. 58), así el saldo no queda negativo.</summary>
    public async Task<Resultado> CuentaCorriente(int id)
    {
        var s = await db.ImpuestosServicios.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return NoExiste();
        var unidad = await db.Unidades.AsNoTracking().FirstAsync(u => u.Id == s.BusinessUnitId);
        var cargos = await db.CargosImpuestos.AsNoTracking().Where(c => c.TaxServiceId == id).ToListAsync();

        // (fecha, orden dentro del día: carga, interés, pago) para que el saldo acumulado se lea en orden.
        var lineas = new List<(DateOnly Fecha, int Orden, int Cargo, string Tipo, string Concepto, decimal Importe)>();
        foreach (var c in cargos)
        {
            lineas.Add((c.Period, 0, c.Id, "carga", $"{s.Name} {Mes(c.Period)}", c.Amount));
            if (c.PaidDate is { } pagado)
            {
                var pago = c.PaidAmount ?? c.Amount;
                if (pago > c.Amount) lineas.Add((pagado, 1, c.Id, "interes", $"Interés {s.Name} {Mes(c.Period)}", pago - c.Amount));
                lineas.Add((pagado, 2, c.Id, "pago", $"Pago {s.Name} {Mes(c.Period)}", pago));
            }
        }

        var saldo = 0m;
        var movimientos = new List<MovimientoCuentaDto>();
        foreach (var l in lineas.OrderBy(l => l.Fecha).ThenBy(l => l.Orden).ThenBy(l => l.Cargo))
        {
            saldo += l.Tipo == "pago" ? -l.Importe : l.Importe;
            movimientos.Add(new MovimientoCuentaDto(l.Cargo, l.Fecha, l.Tipo, l.Concepto, l.Importe, saldo));
        }
        return new Resultado(200, new CuentaCorrienteDto(s.Id, s.Name, s.ServiceType, unidad.Id, unidad.Name, s.IsActive, saldo, movimientos));
    }

    private static Resultado NoExiste() => new(404, new { mensaje = "El impuesto o servicio no existe" });

    private static Resultado Invalido(string campo, string mensaje) =>
        new(400, new { mensaje, errores = new[] { new { campo, mensaje } } });

    private async Task Auditar(int userId, string accion, string tabla, int registro, int unidadId, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = tabla, RecordId = registro,
            BusinessUnitId = unidadId, Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }
}
