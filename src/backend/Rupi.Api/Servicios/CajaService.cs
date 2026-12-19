using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

public record ComprobanteDto(int Id, string Unidad, DateOnly Fecha, string Operacion, string Grupo, bool EsIngreso, string Canal,
    string? CuentaBancaria, string Moneda, decimal Importe, decimal ImporteQueSuma, bool Anulado, DateTime? AnuladoEl, string? Planilla,
    string? PagarA, string Concepto, string? Residente);

/// <summary>Parámetros del flujo de caja (HU05), todos como texto para poder rechazar con el nombre del campo.</summary>
public class FlujoCajaConsulta
{
    public string? From { get; set; }
    public string? To { get; set; }
    public string? Channel { get; set; }
    public string? BankAccountId { get; set; }
    public string? BusinessUnitId { get; set; }
    public string? CashOperationId { get; set; }
    public string? CurrencyId { get; set; }
    public string? Pagina { get; set; }
    public string? Tamano { get; set; }
}

/// <summary>HU04: registrar, editar, anular y consultar el comprobante de movimientos de caja. Nada se borra; cada alta, edición y
/// anulación deja su registro en audit_log. La seña es un ingreso que además acredita al residente (decisión del 13/12).</summary>
public class CajaService(RupiDbContext db)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    private static string Limpio(string? t) => (t ?? "").Trim();
    private static string? OpcionalLimpio(string? t) => string.IsNullOrWhiteSpace(t) ? null : t.Trim();

    /// <summary>La seña se reconoce por el nombre de la operación («Seña», sin distinguir mayúsculas): si el catálogo la renombra, deja de pedir residente.
    /// Queda documentado en docs/historias/HU04-caja.md; una marca propia en cash_operations sería un cambio de esquema (pendiente de Ramiro).</summary>
    private static bool EsSena(OperacionCaja o) => o.Name.Trim().Equals("Seña", StringComparison.OrdinalIgnoreCase);

    private static Resultado Invalido(string campo, string mensaje) =>
        new(400, new { mensaje, errores = new[] { new { campo, mensaje } } });

    private sealed record Datos(OperacionCaja Operacion, GrupoOperacionCaja Grupo, bool EsIngreso, string Canal, int? ResidenteId);

    /// <summary>Reglas que dependen del catálogo: todo debe existir y estar activo; el canal sale de la operación (is_cash);
    /// el banco pide cuenta y el efectivo pide nº de planilla (AC2, AC3); la seña pide residente.</summary>
    private async Task<(Resultado? Error, Datos? Datos)> Resolver(MovimientoCajaRequest p, int? residenteExistente = null)
    {
        if (!await db.Unidades.AnyAsync(u => u.Id == p.BusinessUnitId && u.IsActive))
            return (Invalido("businessUnitId", "La unidad de gestión no existe o está inactiva"), null);
        var op = await db.OperacionesCaja.AsNoTracking().FirstOrDefaultAsync(o => o.Id == p.CashOperationId && o.IsActive);
        var grupo = op is null ? null : await db.GruposOperacionCaja.AsNoTracking().FirstOrDefaultAsync(g => g.Id == op.CashOperationGroupId && g.IsActive);
        if (op is null || grupo is null)
            return (Invalido("cashOperationId", "La operación no existe o está inactiva"), null);
        if (!await db.Monedas.AnyAsync(m => m.Id == p.CurrencyId))
            return (Invalido("currencyId", "La moneda no existe"), null);

        var canal = op.IsCash ? "efectivo" : "banco";
        if (canal == "banco")
        {
            if (p.BankAccountId is null || !await db.CuentasBancarias.AnyAsync(c => c.Id == p.BankAccountId && c.IsActive))
                return (Invalido("bankAccountId", "Elegí una cuenta bancaria activa para el pago bancario"), null);
        }
        else if (string.IsNullOrWhiteSpace(p.ReceiptNumber))
            return (Invalido("receiptNumber", "Falta el nº de planilla (solo el pago bancario puede ir sin planilla)"), null);

        int? residente = residenteExistente;
        if (EsSena(op) && grupo.IsIncome)
        {
            residente ??= p.ResidentId;
            if (residente is null) return (Invalido("residentId", "La seña necesita el residente que la entrega"), null);
            if (!await db.Residentes.AnyAsync(r => r.Id == residente && r.IsActive))
                return (Invalido("residentId", "El residente no existe o está inactivo"), null);
        }
        else residente = null;
        return (null, new Datos(op, grupo, grupo.IsIncome, canal, residente));
    }

    private static void Copiar(MovimientoCajaRequest p, Datos d, MovimientoCaja m)
    {
        m.BusinessUnitId = p.BusinessUnitId!.Value;
        m.CashOperationId = d.Operacion.Id;
        m.CurrencyId = p.CurrencyId!.Value;
        m.MovementDate = p.MovementDate!.Value;
        m.Channel = d.Canal;
        m.BankAccountId = d.Canal == "banco" ? p.BankAccountId : null;
        m.Amount = p.Amount!.Value;
        m.ReceiptNumber = OpcionalLimpio(p.ReceiptNumber);
        m.PaidTo = OpcionalLimpio(p.PaidTo);
        m.Observations = Limpio(p.Observations);
    }

    /// <summary>«Anulación » + el concepto del asiento original con la primera letra en minúscula (seña o cobranza), dentro de los 80 caracteres de la columna.</summary>
    private static string ConceptoAnulacion(string original)
    {
        var c = original.Trim();
        var texto = "Anulación " + (c.Length > 0 ? char.ToLowerInvariant(c[0]) + c[1..] : c);
        return texto.Length <= 80 ? texto : texto[..80];
    }

    private static string ConceptoSena(DateOnly fecha) => $"Seña reserva {fecha.Year}";

    public async Task<Resultado> Registrar(int actorId, MovimientoCajaRequest p)
    {
        var (error, d) = await Resolver(p);
        if (error is not null) return error;
        await using var tx = await db.Database.BeginTransactionAsync();
        var m = new MovimientoCaja { IsVoided = false };
        Copiar(p, d!, m);
        db.MovimientosCaja.Add(m);
        await db.SaveChangesAsync();
        if (d!.ResidenteId is { } rid)
        {
            db.AsientosCuentaResidente.Add(new AsientoCuentaResidente
            {
                ResidentId = rid, CashMovementId = m.Id, EntryDate = m.MovementDate, Concept = ConceptoSena(m.MovementDate),
                EntryType = "pago", Amount = m.Amount
            });
            await db.SaveChangesAsync();
        }
        await Auditar(actorId, "crear", m, new { m.Amount, m.Channel, esIngreso = d.EsIngreso, residente = d.ResidenteId });
        await tx.CommitAsync();
        return new Resultado(201, new { id = m.Id, mensaje = $"Se registró el movimiento de {Pesos(m.Amount)}" });
    }

    /// <summary>HU09c: crea el egreso que paga un impuesto o servicio. Con las mismas reglas del alta (canal, planilla o cuenta, unidad y moneda activas) más que la
    /// operación sea un egreso. No abre transacción ni confirma: lo hace quien lo llama, junto con el cierre del cargo.</summary>
    public async Task<(Resultado? Error, MovimientoCaja? Movimiento)> RegistrarEgresoDeImpuesto(int actorId, MovimientoCajaRequest p)
    {
        var (error, d) = await Resolver(p);
        if (error is not null) return (error, null);
        if (d!.EsIngreso) return (Invalido("cashOperationId", "El pago de un impuesto o servicio tiene que ser un egreso"), null);
        var m = new MovimientoCaja { IsVoided = false };
        Copiar(p, d, m);
        db.MovimientosCaja.Add(m);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", m, new { m.Amount, m.Channel, esIngreso = false, impuesto = true });
        return (null, m);
    }

    public async Task<Resultado> Editar(int actorId, int id, MovimientoCajaRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Se bloquea la fila para que una edición y una anulación simultáneas no se pisen.
        await db.Database.ExecuteSqlRawAsync("SELECT id FROM cash_movements WHERE id = {0} FOR UPDATE", id);
        var m = await db.MovimientosCaja.FirstOrDefaultAsync(x => x.Id == id);
        if (m is null) return NoExiste();
        if (m.IsVoided) return new Resultado(409, new { mensaje = "El movimiento está anulado: no se puede editar" });
        // Una cobranza con importes aplicados a cuotas no puede quedar por debajo de lo aplicado.
        var aplicado = await db.AplicacionesPago.AsNoTracking().Where(a => a.CashMovementId == id).SumAsync(a => (decimal?)a.AppliedAmount) ?? 0m;
        if (aplicado > 0 && p.Amount < aplicado)
            return new Resultado(409, new { mensaje = $"La cobranza ya tiene {Pesos(aplicado)} aplicados a cuotas: el importe no puede ser menor" });
        // Un egreso que pagó un impuesto o servicio: el importe lo fija el pago (el cargo y la caja tienen que coincidir).
        var cargo = await db.CargosImpuestos.FirstOrDefaultAsync(c => c.CashMovementId == id);
        if (cargo is not null && p.Amount != m.Amount)
            return new Resultado(409, new { mensaje = "El importe lo fija el pago del impuesto o servicio: no se puede cambiar" });
        var asiento = await db.AsientosCuentaResidente.FirstOrDefaultAsync(a => a.CashMovementId == id && a.EntryType == "pago");
        var (error, d) = await Resolver(p, asiento?.ResidentId);
        if (error is not null) return error;
        if (cargo is not null && d!.EsIngreso)
            return Invalido("cashOperationId", "El movimiento pagó un impuesto o servicio: tiene que seguir siendo un egreso");
        // Un movimiento que acredita a un residente (seña o cobranza) tiene que seguir siendo un ingreso.
        if (asiento is not null && !d!.EsIngreso)
            return Invalido("cashOperationId", "El movimiento acredita a un residente: tiene que seguir siendo un ingreso");
        var antes = new { m.BusinessUnitId, m.CashOperationId, m.CurrencyId, m.MovementDate, m.Amount, m.Channel, m.BankAccountId, m.ReceiptNumber, m.PaidTo, m.Observations };
        Copiar(p, d!, m);
        if (cargo is not null) cargo.PaidDate = m.MovementDate;   // la fecha de pago del cargo sigue a la del egreso
        if (asiento is not null)
        {
            asiento.Amount = m.Amount;
            asiento.EntryDate = m.MovementDate;
            if (EsSena(d!.Operacion)) asiento.Concept = ConceptoSena(m.MovementDate); // la cobranza conserva su concepto «Cobranza cuota mm/aaaa»
        }
        await db.SaveChangesAsync();
        await Auditar(actorId, "modificar", m, new { antes, despues = new { m.BusinessUnitId, m.CashOperationId, m.CurrencyId, m.MovementDate, m.Amount, m.Channel, m.BankAccountId, m.ReceiptNumber, m.PaidTo, m.Observations } });
        await tx.CommitAsync();
        return new Resultado(200, new { id = m.Id, mensaje = "Se corrigió el movimiento" });
    }

    public async Task<Resultado> Anular(int actorId, int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT id FROM cash_movements WHERE id = {0} FOR UPDATE", id);
        var m = await db.MovimientosCaja.FirstOrDefaultAsync(x => x.Id == id);
        if (m is null) return NoExiste();
        if (m.IsVoided) return new Resultado(409, new { mensaje = "El movimiento ya está anulado" });
        if (await db.AplicacionesPago.AnyAsync(a => a.CashMovementId == id))
            return new Resultado(409, new { mensaje = "La cobranza tiene importes aplicados a cuotas: no se puede anular" });
        if (await db.CargosImpuestos.AnyAsync(c => c.CashMovementId == id))
            return new Resultado(409, new { mensaje = "El movimiento pagó un impuesto o servicio: no se puede anular" });
        m.IsVoided = true;
        m.VoidedAt = Ahora();
        m.VoidedBy = actorId;
        // Una seña anulada deja de acreditar al residente: se asienta un cargo igual (no se borra ningún asiento).
        var asiento = await db.AsientosCuentaResidente.AsNoTracking().FirstOrDefaultAsync(a => a.CashMovementId == id && a.EntryType == "pago");
        if (asiento is not null)
            db.AsientosCuentaResidente.Add(new AsientoCuentaResidente
            {
                ResidentId = asiento.ResidentId, CashMovementId = id, EntryDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Concept = ConceptoAnulacion(asiento.Concept), EntryType = "cargo", Amount = asiento.Amount
            });
        await db.SaveChangesAsync();
        await Auditar(actorId, "anular", m, new { m.Amount });
        await tx.CommitAsync();
        return new Resultado(200, new { id = m.Id, mensaje = "Se anuló el movimiento" });
    }

    private static DateOnly? Fecha(string? t) =>
        DateOnly.TryParseExact(t, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) && d.Year is >= 2000 and <= 2100 ? d : null;

    /// <summary>HU05: movimientos del rango [from, to] con totales de todo el filtro (no de la página). Un anulado se muestra y suma 0.
    /// Con más de una moneda no se suman entre sí: los totales generales quedan en null y `totales` trae uno por moneda.</summary>
    public async Task<Resultado> Flujo(FlujoCajaConsulta c)
    {
        if (string.IsNullOrWhiteSpace(c.From)) return Invalido("from", "La fecha desde es obligatoria");
        if (Fecha(c.From) is not { } desde) return Invalido("from", "La fecha desde no es válida (aaaa-mm-dd, años 2000 a 2100)");
        if (string.IsNullOrWhiteSpace(c.To)) return Invalido("to", "La fecha hasta es obligatoria");
        if (Fecha(c.To) is not { } hasta) return Invalido("to", "La fecha hasta no es válida (aaaa-mm-dd, años 2000 a 2100)");
        if (desde > hasta) return Invalido("from", "La fecha desde no puede ser posterior a la fecha hasta");
        string? canal = null;
        if (!string.IsNullOrWhiteSpace(c.Channel))
        {
            canal = c.Channel.Trim().ToLowerInvariant();
            if (canal is not ("efectivo" or "banco")) return Invalido("channel", "El canal debe ser efectivo o banco");
        }
        static bool Id(string? t, out int? v)
        {
            v = null;
            if (string.IsNullOrWhiteSpace(t)) return true;
            if (!int.TryParse(t, out var n) || n < 1) return false;
            v = n; return true;
        }
        if (!Id(c.BankAccountId, out var cuenta)) return Invalido("bankAccountId", "La cuenta bancaria no es válida");
        if (!Id(c.BusinessUnitId, out var unidad)) return Invalido("businessUnitId", "La unidad de gestión no es válida");
        if (!Id(c.CashOperationId, out var operacion)) return Invalido("cashOperationId", "La operación no es válida");
        if (!Id(c.CurrencyId, out var moneda)) return Invalido("currencyId", "La moneda no es válida");
        if (cuenta is not null && canal == "efectivo") return Invalido("bankAccountId", "Una cuenta bancaria no se combina con el canal efectivo");
        var (pagina, tamano, error) = Paginacion.Leer(c.Pagina, c.Tamano);
        if (error is not null) return new Resultado(400, new { mensaje = error });

        var q = from m in db.MovimientosCaja.AsNoTracking()
                where m.MovementDate >= desde && m.MovementDate <= hasta
                join u in db.Unidades on m.BusinessUnitId equals u.Id
                join o in db.OperacionesCaja on m.CashOperationId equals o.Id
                join g in db.GruposOperacionCaja on o.CashOperationGroupId equals g.Id
                join mo in db.Monedas on m.CurrencyId equals mo.Id
                join cb in db.CuentasBancarias on m.BankAccountId equals cb.Id into cuentas
                from cb in cuentas.DefaultIfEmpty()
                select new { m, Unidad = u.Name, Operacion = o.Name, Grupo = g.Name, EsIngreso = g.IsIncome, Moneda = mo.Code, Cuenta = cb == null ? null : cb.Name };
        if (canal is not null) q = q.Where(x => x.m.Channel == canal);
        if (cuenta is not null) q = q.Where(x => x.m.BankAccountId == cuenta);
        if (unidad is not null) q = q.Where(x => x.m.BusinessUnitId == unidad);
        if (operacion is not null) q = q.Where(x => x.m.CashOperationId == operacion);
        if (moneda is not null) q = q.Where(x => x.m.CurrencyId == moneda);

        var porMoneda = await q.Where(x => !x.m.IsVoided).GroupBy(x => x.Moneda)
            .Select(g => new { Moneda = g.Key, Ingresos = g.Where(x => x.EsIngreso).Sum(x => x.m.Amount), Egresos = g.Where(x => !x.EsIngreso).Sum(x => x.m.Amount) })
            .OrderBy(x => x.Moneda).ToListAsync();
        var totales = porMoneda.Select(x => new { currency = x.Moneda, ingresos = x.Ingresos, egresos = x.Egresos, neto = x.Ingresos - x.Egresos }).ToList();
        var unica = porMoneda.Count <= 1;
        var lista = await Paginacion.Paginar(q.OrderBy(x => x.m.MovementDate).ThenBy(x => x.m.Id),
            x => (object)new
            {
                id = x.m.Id, date = x.m.MovementDate, businessUnitId = x.m.BusinessUnitId, unit = x.Unidad, operation = x.Operacion, group = x.Grupo, isIncome = x.EsIngreso,
                channel = x.m.Channel, bankAccount = x.Cuenta, currency = x.Moneda, amount = x.m.Amount, countedAmount = x.m.IsVoided ? 0m : x.m.Amount,
                isVoided = x.m.IsVoided, receiptNumber = x.m.ReceiptNumber, paidTo = x.m.PaidTo, concept = x.m.Observations
            }, pagina, tamano);
        return new Resultado(200, new
        {
            items = lista.Items, total = lista.Total, pagina = lista.Pagina, tamano = lista.Tamano,
            ingresos = unica ? porMoneda.FirstOrDefault()?.Ingresos ?? 0m : (decimal?)null,
            egresos = unica ? porMoneda.FirstOrDefault()?.Egresos ?? 0m : (decimal?)null,
            neto = unica ? (porMoneda.FirstOrDefault()?.Ingresos ?? 0m) - (porMoneda.FirstOrDefault()?.Egresos ?? 0m) : (decimal?)null,
            totales
        });
    }

    public async Task<Resultado> Comprobante(int id)
    {
        var q = from m in db.MovimientosCaja.AsNoTracking()
                where m.Id == id
                join u in db.Unidades on m.BusinessUnitId equals u.Id
                join o in db.OperacionesCaja on m.CashOperationId equals o.Id
                join g in db.GruposOperacionCaja on o.CashOperationGroupId equals g.Id
                join mo in db.Monedas on m.CurrencyId equals mo.Id
                join cb in db.CuentasBancarias on m.BankAccountId equals cb.Id into cuentas
                from cb in cuentas.DefaultIfEmpty()
                select new { m, Unidad = u.Name, Operacion = o.Name, Grupo = g.Name, EsIngreso = g.IsIncome, Moneda = mo.Code, Cuenta = cb == null ? null : cb.Name };
        var f = await q.FirstOrDefaultAsync();
        if (f is null) return NoExiste();
        var m2 = f.m;
        var residente = await (from a in db.AsientosCuentaResidente.AsNoTracking()
                               where a.CashMovementId == id && a.EntryType == "pago"
                               join r in db.Residentes on a.ResidentId equals r.Id
                               select r.LastName + ", " + r.FirstName).FirstOrDefaultAsync();
        return new Resultado(200, new ComprobanteDto(m2.Id, f.Unidad, m2.MovementDate, f.Operacion, f.Grupo, f.EsIngreso, m2.Channel, f.Cuenta,
            f.Moneda, m2.Amount, m2.IsVoided ? 0m : m2.Amount, m2.IsVoided, m2.VoidedAt, m2.ReceiptNumber, m2.PaidTo, m2.Observations ?? "", residente));
    }

    private static string Pesos(decimal importe) =>
        "$ " + importe.ToString("#,##0.00", new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });

    private static Resultado NoExiste() => new(404, new { mensaje = "El movimiento no existe" });

    private async Task Auditar(int userId, string accion, MovimientoCaja m, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = "cash_movements", RecordId = m.Id,
            BusinessUnitId = m.BusinessUnitId, Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }
}
