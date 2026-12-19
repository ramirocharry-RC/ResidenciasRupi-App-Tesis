using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// HU07c1: cuenta corriente de un residente. ÚNICA definición del saldo (ADR-012), usada por la consulta de la cuenta, por el contexto de la cobranza y,
/// más adelante, por el cuadro de deuda. Nunca se guarda: se deriva.
/// cargos = importe de las cuotas (monthly_fees, fechadas el primer día de su período) + asientos «cargo» (anulaciones de cobranza);
/// pagos = asientos «pago»; saldo = cargos − pagos (positivo = debe, negativo = saldo a favor).
/// Los cargos de cuotas NO se asientan en resident_account_entries (se contarían dos veces).
/// </summary>
public class CuentaCorrienteService(RupiDbContext db)
{
    /// <summary>Cargos y pagos de los residentes hasta una fecha (sin fecha: todos). Es la fórmula del saldo: no se repite en ningún otro lado. Las cuotas se fechan el
    /// primer día de su período; los asientos, en su fecha. Solo aparecen los residentes con algún movimiento.</summary>
    public async Task<Dictionary<int, (decimal Cargos, decimal Pagos)>> TotalesPorResidente(DateOnly? hasta = null, int? residenteId = null)
    {
        var cuotas = db.CuotasMensuales.AsNoTracking().Where(f => (residenteId == null || f.ResidentId == residenteId) && (hasta == null || f.Period <= hasta));
        var asientos = db.AsientosCuentaResidente.AsNoTracking().Where(a => (residenteId == null || a.ResidentId == residenteId) && (hasta == null || a.EntryDate <= hasta));
        var deCuotas = await cuotas.GroupBy(f => f.ResidentId).Select(g => new { Id = g.Key, Total = g.Sum(f => f.Amount) }).ToListAsync();
        var deAsientos = await asientos.GroupBy(a => new { a.ResidentId, a.EntryType }).Select(g => new { Id = g.Key.ResidentId, Tipo = g.Key.EntryType, Total = g.Sum(a => a.Amount) }).ToListAsync();
        var r = new Dictionary<int, (decimal Cargos, decimal Pagos)>();
        foreach (var c in deCuotas) r[c.Id] = (c.Total, 0m);
        foreach (var a in deAsientos)
        {
            var (cargos, pagos) = r.GetValueOrDefault(a.Id);
            r[a.Id] = a.Tipo == "cargo" ? (cargos + a.Total, pagos) : (cargos, pagos + a.Total);
        }
        return r;
    }

    /// <summary>Cargos y pagos del residente. Misma fórmula (TotalesPorResidente).</summary>
    public async Task<(decimal Cargos, decimal Pagos)> Totales(int residenteId, DateOnly? hasta = null)
        => (await TotalesPorResidente(hasta, residenteId)).GetValueOrDefault(residenteId);

    public async Task<decimal> Saldo(int residenteId, DateOnly? hasta = null)
    {
        var (cargos, pagos) = await Totales(residenteId, hasta);
        return cargos - pagos;
    }

    /// <summary>Movimientos en orden cronológico (fecha; con la misma fecha primero el cargo y después el pago; luego por id) con el saldo acumulado de TODA la
    /// cuenta en cada fila, paginados. 404 si el residente no existe.</summary>
    public async Task<Resultado> Consultar(int residenteId, int pagina, int tamano)
    {
        var r = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == residenteId);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var cuotas = await db.CuotasMensuales.AsNoTracking().Where(f => f.ResidentId == residenteId).ToListAsync();
        var asientos = await db.AsientosCuentaResidente.AsNoTracking().Where(a => a.ResidentId == residenteId).ToListAsync();
        var movimientos = cuotas.Select(f => new Fila(f.Period, 0, f.Id, "cargo", f.Concept, f.Amount, f.Id, null, null, f.DueDate, f.Status, f.ConceptType))
            .Concat(asientos.Select(a => new Fila(a.EntryDate, a.EntryType == "cargo" ? 0 : 1, a.Id, a.EntryType, a.Concept, a.Amount, a.MonthlyFeeId, a.Id, a.CashMovementId, null, null, null)))
            // Primero fecha; con la misma fecha, los cargos antes que los pagos; las cuotas antes que los asientos y luego el id: el orden es siempre el mismo.
            .OrderBy(m => m.Fecha).ThenBy(m => m.Orden).ThenBy(m => m.DueDate is null ? 1 : 0).ThenBy(m => m.Id).ToList();
        decimal acumulado = 0, cargos = 0, pagos = 0;
        var filas = new List<object>(movimientos.Count);
        foreach (var m in movimientos)
        {
            if (m.Tipo == "cargo") { acumulado += m.Importe; cargos += m.Importe; } else { acumulado -= m.Importe; pagos += m.Importe; }
            filas.Add(new
            {
                date = m.Fecha, kind = m.Tipo, origin = Origen(m), concept = m.Concepto, amount = m.Importe, balance = acumulado,
                monthlyFeeId = m.CuotaId, entryId = m.AsientoId, cashMovementId = m.MovimientoId, dueDate = m.DueDate, status = m.Estado, conceptType = m.TipoConcepto
            });
        }
        var items = filas.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        return new Resultado(200, new
        {
            residentId = r.Id, residentName = $"{r.FirstName} {r.LastName}", isActive = r.IsActive,
            charges = cargos, payments = pagos, balance = cargos - pagos,
            items, total = filas.Count, pagina, tamano
        });
    }

    /// <summary>De dónde viene la fila (derivado, sin columna nueva), para que un descuento o un interés no se confunda con plata cobrada ni con una anulación:
    /// cuota (monthly_fees) · cobranza (pago con movimiento de caja) · anulacion (cargo con movimiento de caja) · descuento (pago sin movimiento) · interes (cargo sin cuota ni movimiento).</summary>
    private static string Origen(Fila m) => m.DueDate is not null ? "cuota"
        : m.Tipo == "pago" ? (m.MovimientoId is not null ? "cobranza" : "descuento")
        : m.MovimientoId is not null ? "anulacion" : "interes";

    private sealed record Fila(DateOnly Fecha, int Orden, int Id, string Tipo, string Concepto, decimal Importe, int? CuotaId, int? AsientoId, int? MovimientoId,
        DateOnly? DueDate, string? Estado, string? TipoConcepto);
}
