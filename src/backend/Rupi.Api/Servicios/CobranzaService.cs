using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>HU07b1: registrar la cobranza de un residente. Una sola transacción: el ingreso en caja, el asiento «pago» de su cuenta corriente y la fila del historial.
/// No toca el estado de las cuotas (HU07b2 reparte la cobranza). Un residente dado de baja también puede pagar deuda vieja.</summary>
public class CobranzaService(RupiDbContext db, CuentaCorrienteService cuenta)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
    private static Resultado Invalido(string campo, string mensaje) => new(400, new { mensaje, errores = new[] { new { campo, mensaje } } });
    private static string Pesos(decimal v) => "$ " + v.ToString("#,##0.00", new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });

    public async Task<Resultado> Registrar(int actorId, int residenteId, CobranzaRequest p)
    {
        var residente = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == residenteId);
        if (residente is null) return new Resultado(404, new { mensaje = "El residente no existe" });

        if (!await db.Unidades.AnyAsync(u => u.Id == p.BusinessUnitId && u.IsActive))
            return Invalido("businessUnitId", "La unidad de gestión no existe o está inactiva");
        var op = await db.OperacionesCaja.AsNoTracking().FirstOrDefaultAsync(o => o.Id == p.CashOperationId && o.IsActive);
        var grupo = op is null ? null : await db.GruposOperacionCaja.AsNoTracking().FirstOrDefaultAsync(g => g.Id == op.CashOperationGroupId && g.IsActive);
        if (op is null || grupo is null) return Invalido("cashOperationId", "La operación no existe o está inactiva");
        if (!grupo.IsIncome) return Invalido("cashOperationId", "La cobranza necesita una operación de ingreso");
        if (!await db.Monedas.AnyAsync(m => m.Id == p.CurrencyId)) return Invalido("currencyId", "La moneda no existe");

        var canal = op.IsCash ? "efectivo" : "banco";
        if (canal == "banco")
        {
            if (p.BankAccountId is null || !await db.CuentasBancarias.AnyAsync(c => c.Id == p.BankAccountId && c.IsActive))
                return Invalido("bankAccountId", "Elegí una cuenta bancaria activa para el cobro bancario");
        }
        else if (string.IsNullOrWhiteSpace(p.ReceiptNumber))
            return Invalido("receiptNumber", "Falta el nº de planilla (solo el cobro bancario puede ir sin planilla)");

        var fecha = p.MovementDate!.Value;
        var importe = p.Amount!.Value;
        var concepto = $"Cobranza cuota {p.Period!.Value.Month:00}/{p.Period.Value.Year}";
        await using var tx = await db.Database.BeginTransactionAsync();
        var m = new MovimientoCaja
        {
            BusinessUnitId = p.BusinessUnitId!.Value, CashOperationId = op.Id, CurrencyId = p.CurrencyId!.Value, MovementDate = fecha, Channel = canal,
            BankAccountId = canal == "banco" ? p.BankAccountId : null, Amount = importe,
            ReceiptNumber = string.IsNullOrWhiteSpace(p.ReceiptNumber) ? null : p.ReceiptNumber.Trim(), IsVoided = false,
            Observations = string.IsNullOrWhiteSpace(p.Observations) ? concepto : $"{concepto}. {p.Observations.Trim()}"
        };
        db.MovimientosCaja.Add(m);
        await db.SaveChangesAsync();
        var asiento = new AsientoCuentaResidente
        {
            ResidentId = residenteId, CashMovementId = m.Id, EntryDate = fecha, Concept = concepto, EntryType = "pago", Amount = importe
        };
        db.AsientosCuentaResidente.Add(asiento);
        await db.SaveChangesAsync();
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "cash_movements", RecordId = m.Id, BusinessUnitId = m.BusinessUnitId,
            Detail = JsonSerializer.Serialize(new { cobranza = true, importe, canal, residenteId, asientoId = asiento.Id, periodo = concepto })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(201, new { id = m.Id, asientoId = asiento.Id, mensaje = $"Se registró la cobranza de {Pesos(importe)} de {residente.FirstName} {residente.LastName}" });
    }

    /// <summary>Lo que necesita el formulario de cobranza y nada más: el residente (también uno dado de baja), la unidad de su cama actual, su saldo
    /// (el de la cuenta corriente, CuentaCorrienteService: cuotas y anulaciones menos pagos; positivo = debe, negativo = saldo a favor) y solo listas de lectura: unidades activas, operaciones de ingreso activas, monedas y cuentas bancarias activas.</summary>
    public async Task<Resultado> Contexto(int residenteId)
    {
        var r = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == residenteId);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var unidad = await (from a in db.AsignacionesDeCama.AsNoTracking()
                            where a.ResidentId == residenteId && a.EndDate == null
                            join c in db.Camas.AsNoTracking() on a.BedId equals c.Id
                            join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id
                            select (int?)h.BusinessUnitId).FirstOrDefaultAsync();
        var saldo = await cuenta.Saldo(residenteId);
        var unidades = await db.Unidades.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.Name).ThenBy(u => u.Id).Select(u => new { u.Id, u.Name }).ToListAsync();
        var operaciones = await (from o in db.OperacionesCaja.AsNoTracking()
                                 join g in db.GruposOperacionCaja.AsNoTracking() on o.CashOperationGroupId equals g.Id
                                 where o.IsActive && g.IsActive && g.IsIncome
                                 orderby g.Name, o.Name, o.Id
                                 select new { o.Id, o.Name, o.IsCash }).ToListAsync();
        var monedas = await db.Monedas.AsNoTracking().OrderBy(m => m.Code).Select(m => new { m.Id, m.Code, m.Name }).ToListAsync();
        var cuentas = await db.CuentasBancarias.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name).ThenBy(c => c.Id).Select(c => new { c.Id, c.Name }).ToListAsync();
        return new Resultado(200, new
        {
            residentId = r.Id, residentName = $"{r.FirstName} {r.LastName}", isActive = r.IsActive, businessUnitId = unidad, balance = saldo,
            units = unidades, operations = operaciones, currencies = monedas, bankAccounts = cuentas
        });
    }

    /// <summary>HU07b2, pantalla: la cobranza (importe, aplicado, restante) y las cuotas pendientes de su residente con su saldo (importe menos lo aplicado de cualquier
    /// cobranza). Una cuota sin saldo (pagada o de importe 0) no se ofrece. Solo lectura.</summary>
    public async Task<Resultado> ContextoAplicar(int movimientoId)
    {
        var m = await db.MovimientosCaja.AsNoTracking().FirstOrDefaultAsync(x => x.Id == movimientoId);
        if (m is null) return new Resultado(404, new { mensaje = "La cobranza no existe" });
        if (m.IsVoided) return new Resultado(409, new { mensaje = "La cobranza está anulada: no se puede aplicar" });
        var esIngreso = await (from o in db.OperacionesCaja.AsNoTracking() where o.Id == m.CashOperationId
                               join g in db.GruposOperacionCaja.AsNoTracking() on o.CashOperationGroupId equals g.Id select g.IsIncome).FirstOrDefaultAsync();
        var asiento = await db.AsientosCuentaResidente.AsNoTracking().OrderBy(a => a.Id).FirstOrDefaultAsync(a => a.CashMovementId == m.Id && a.EntryType == "pago");
        if (!esIngreso || asiento is null) return new Resultado(409, new { mensaje = "El movimiento no es una cobranza de un residente: no se puede aplicar a cuotas" });
        var r = await db.Residentes.AsNoTracking().FirstAsync(x => x.Id == asiento.ResidentId);
        var aplicado = await db.AplicacionesPago.AsNoTracking().Where(a => a.CashMovementId == m.Id).SumAsync(a => (decimal?)a.AppliedAmount) ?? 0m;
        // No se ofrece una cuota a la que ESTA cobranza ya se aplicó (aplicarla otra vez daría 409); otra cobranza sí puede aplicarse a ella.
        var yaDeEsta = db.AplicacionesPago.AsNoTracking().Where(a => a.CashMovementId == m.Id).Select(a => a.MonthlyFeeId);
        var cuotas = await db.CuotasMensuales.AsNoTracking().Where(c => c.ResidentId == r.Id && c.Status == "pendiente" && !yaDeEsta.Contains(c.Id)).OrderBy(c => c.Period).ThenBy(c => c.Id).ToListAsync();
        var ids = cuotas.Select(c => c.Id).ToArray();
        var enCuotas = await db.AplicacionesPago.AsNoTracking().Where(a => ids.Contains(a.MonthlyFeeId)).GroupBy(a => a.MonthlyFeeId)
            .Select(g => new { Id = g.Key, Total = g.Sum(a => a.AppliedAmount) }).ToDictionaryAsync(x => x.Id, x => x.Total);
        var fees = cuotas.Select(c => new { id = c.Id, concept = c.Concept, period = c.Period, dueDate = c.DueDate, amount = c.Amount, applied = enCuotas.GetValueOrDefault(c.Id),
                balance = c.Amount - enCuotas.GetValueOrDefault(c.Id) }).Where(c => c.balance > 0).ToList();
        return new Resultado(200, new { cashMovementId = m.Id, residentId = r.Id, residentName = $"{r.FirstName} {r.LastName}", amount = m.Amount, applied = aplicado, remaining = m.Amount - aplicado, fees });
    }

    /// <summary>HU07b2: reparte una cobranza entre cuotas pendientes de su residente. De cada cuota se aplica como mucho su saldo (importe menos lo ya aplicado de
    /// cualquier cobranza); lo que sobra de la cobranza queda sin aplicar, a favor del residente, y se avisa. Una sola transacción: la fila de la cobranza y las cuotas
    /// se bloquean (cuotas en orden de id) para que dos pedidos simultáneos no apliquen de más. No crea asientos: el pago ya está en la cuenta corriente.</summary>
    public async Task<Resultado> Aplicar(int actorId, int movimientoId, AplicarCobranzaRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT id FROM cash_movements WHERE id = {0} FOR UPDATE", movimientoId);
        var m = await db.MovimientosCaja.FirstOrDefaultAsync(x => x.Id == movimientoId);
        if (m is null) return new Resultado(404, new { mensaje = "La cobranza no existe" });
        if (m.IsVoided) return new Resultado(409, new { mensaje = "La cobranza está anulada: no se puede aplicar" });
        var esIngreso = await (from o in db.OperacionesCaja.AsNoTracking() where o.Id == m.CashOperationId
                               join g in db.GruposOperacionCaja.AsNoTracking() on o.CashOperationGroupId equals g.Id select g.IsIncome).FirstOrDefaultAsync();
        var asiento = await db.AsientosCuentaResidente.AsNoTracking().OrderBy(a => a.Id).FirstOrDefaultAsync(a => a.CashMovementId == m.Id && a.EntryType == "pago");
        if (!esIngreso || asiento is null) return new Resultado(409, new { mensaje = "El movimiento no es una cobranza de un residente: no se puede aplicar a cuotas" });

        var pedidas = p.Applications!.Select(a => (Id: a!.MonthlyFeeId!.Value, Importe: a.Amount!.Value)).ToList();
        var ids = pedidas.Select(a => a.Id).OrderBy(i => i).ToArray();
        await db.Database.ExecuteSqlRawAsync("SELECT id FROM monthly_fees WHERE id = ANY({0}) ORDER BY id FOR UPDATE", new object[] { ids });
        var cuotas = await db.CuotasMensuales.Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        if (ids.Any(i => !cuotas.ContainsKey(i)) || cuotas.Values.Any(c => c.ResidentId != asiento.ResidentId))
            return Invalido("applications", "Alguna de las cuotas no existe o no es de este residente");

        var yaAplicado = await db.AplicacionesPago.AsNoTracking().Where(a => a.CashMovementId == m.Id).ToListAsync();
        var repetida = yaAplicado.FirstOrDefault(a => ids.Contains(a.MonthlyFeeId));
        if (repetida is not null)
            return new Resultado(409, new { mensaje = $"Esta cobranza ya se aplicó a la cuota «{cuotas[repetida.MonthlyFeeId].Concept}»" });
        var enCuotas = await db.AplicacionesPago.AsNoTracking().Where(a => ids.Contains(a.MonthlyFeeId)).GroupBy(a => a.MonthlyFeeId)
            .Select(g => new { Id = g.Key, Total = g.Sum(a => a.AppliedAmount) }).ToDictionaryAsync(x => x.Id, x => x.Total);

        foreach (var c in cuotas.Values.OrderBy(c => c.Id))
            if (c.Status != "pendiente" || c.Amount - enCuotas.GetValueOrDefault(c.Id) <= 0)
                return new Resultado(409, new { mensaje = $"La cuota «{c.Concept}» ya está pagada: no se le puede aplicar una cobranza" });

        var restante = m.Amount - yaAplicado.Sum(a => a.AppliedAmount);
        if (restante <= 0) return new Resultado(409, new { mensaje = "La cobranza ya está aplicada por completo" });
        // Regla única con la pantalla: se compara lo APLICABLE (de cada cuota, como mucho su saldo) con lo que queda de la cobranza.
        var aplicable = pedidas.Sum(a => Math.Min(a.Importe, cuotas[a.Id].Amount - enCuotas.GetValueOrDefault(a.Id)));
        if (aplicable > restante)
            return new Resultado(409, new { mensaje = $"Los importes suman {Pesos(aplicable)} y a la cobranza le quedan {Pesos(restante)} por aplicar" });

        var detalle = new List<object>();
        var nuevas = new List<AplicacionPago>();
        decimal aplicadoAhora = 0, recortado = 0;
        foreach (var (id, importe) in pedidas)
        {
            var c = cuotas[id];
            var saldo = c.Amount - enCuotas.GetValueOrDefault(id);
            var aplica = Math.Min(importe, saldo);
            recortado += importe - aplica;
            aplicadoAhora += aplica;
            var queda = saldo - aplica;
            if (queda == 0) c.Status = "pagada";
            var ap = new AplicacionPago { CashMovementId = m.Id, MonthlyFeeId = id, AppliedAmount = aplica };
            nuevas.Add(ap);
            db.AplicacionesPago.Add(ap);
            detalle.Add(new { monthlyFeeId = id, concept = c.Concept, aplicado = aplica, saldoRestante = queda, estado = c.Status });
        }
        await db.SaveChangesAsync();
        var sinAplicar = restante - aplicadoAhora;
        string? aviso = recortado > 0 ? $"Alguna cuota tenía menos saldo que el importe pedido: se aplicó solo su saldo y {Pesos(recortado)} quedaron sin aplicar" : null;
        var mensaje = $"Se aplicaron {Pesos(aplicadoAhora)} de la cobranza a {nuevas.Count} {(nuevas.Count == 1 ? "cuota" : "cuotas")}"
            + (sinAplicar > 0 ? $". Quedan {Pesos(sinAplicar)} sin aplicar, a favor del residente" : "")
            + (aviso is null ? "" : $". {aviso}");
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "payment_applications", RecordId = nuevas[0].Id, BusinessUnitId = m.BusinessUnitId,
            Detail = JsonSerializer.Serialize(new
            {
                cashMovementId = m.Id, residenteId = asiento.ResidentId, aplicado = aplicadoAhora, sinAplicar,
                aplicaciones = nuevas.Select(a => new { id = a.Id, monthlyFeeId = a.MonthlyFeeId, aplicado = a.AppliedAmount })
            })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(200, new { aplicado = aplicadoAhora, sinAplicar, aviso, mensaje, detalle });
    }
}
