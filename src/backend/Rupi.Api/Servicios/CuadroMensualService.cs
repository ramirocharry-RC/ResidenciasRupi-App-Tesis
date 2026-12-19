using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>HU03b (CU34): cuadro mensual. Resume los movimientos de caja de un mes por tipo (ingreso o egreso), grupo y operación, con la cantidad y el importe de cada
/// concepto y los totales por moneda (las monedas no se suman entre sí). Un movimiento anulado no suma ni cuenta (se informa cuántos quedaron afuera). Solo lectura.</summary>
public class CuadroMensualService(RupiDbContext db)
{
    /// <summary>Interpreta el período del pedido («aaaa-mm», años 2000 a 2100). Devuelve el mensaje de error o null.</summary>
    public static string? LeerPeriodo(string? texto, out DateOnly desde)
    {
        desde = default;
        if (string.IsNullOrWhiteSpace(texto)) return "El período es obligatorio";
        if (!DateOnly.TryParseExact(texto.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out desde) || texto.Trim().Length != 7)
            return "El período no es válido (aaaa-mm)";
        if (desde.Year < 2000 || desde.Year > 2100) return "El período debe estar entre los años 2000 y 2100";
        return null;
    }

    /// <summary>`esIngreso` null: ambos tipos. `unidadId` null: todas las residencias (404 si no existe).</summary>
    public async Task<Resultado> Mensual(DateOnly desde, int? unidadId, bool? esIngreso)
    {
        if (unidadId is not null && !await db.Unidades.AnyAsync(u => u.Id == unidadId)) return new Resultado(404, new { mensaje = "La residencia no existe" });
        var hasta = desde.AddMonths(1).AddDays(-1);
        var q = from m in db.MovimientosCaja.AsNoTracking()
                where m.MovementDate >= desde && m.MovementDate <= hasta
                join o in db.OperacionesCaja on m.CashOperationId equals o.Id
                join g in db.GruposOperacionCaja on o.CashOperationGroupId equals g.Id
                join mo in db.Monedas on m.CurrencyId equals mo.Id
                select new { m.BusinessUnitId, m.IsVoided, m.Amount, Operacion = o.Name, Grupo = g.Name, EsIngreso = g.IsIncome, Moneda = mo.Code };
        if (unidadId is not null) q = q.Where(x => x.BusinessUnitId == unidadId);
        if (esIngreso is not null) q = q.Where(x => x.EsIngreso == esIngreso);
        var voidedCount = await q.CountAsync(x => x.IsVoided);
        var lineas = await q.Where(x => !x.IsVoided).GroupBy(x => new { x.EsIngreso, x.Grupo, x.Operacion, x.Moneda })
            .Select(g => new { g.Key.EsIngreso, g.Key.Grupo, g.Key.Operacion, g.Key.Moneda, Cantidad = g.Count(), Importe = g.Sum(x => x.Amount) }).ToListAsync();
        var es = StringComparer.Create(CultureInfo.GetCultureInfo("es-AR"), true);
        var items = lineas.OrderByDescending(l => l.EsIngreso).ThenBy(l => l.Grupo, es).ThenBy(l => l.Operacion, es).ThenBy(l => l.Moneda, StringComparer.Ordinal)
            .Select(l => new { isIncome = l.EsIngreso, group = l.Grupo, operation = l.Operacion, currency = l.Moneda, count = l.Cantidad, amount = l.Importe }).ToList();
        var totales = lineas.GroupBy(l => l.Moneda).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new
            {
                currency = g.Key,
                ingresos = g.Where(l => l.EsIngreso).Sum(l => l.Importe), egresos = g.Where(l => !l.EsIngreso).Sum(l => l.Importe),
                neto = g.Where(l => l.EsIngreso).Sum(l => l.Importe) - g.Where(l => !l.EsIngreso).Sum(l => l.Importe)
            }).ToList();
        return new Resultado(200, new
        {
            period = desde.ToString("yyyy-MM", CultureInfo.InvariantCulture), unitId = unidadId, type = esIngreso is null ? null : esIngreso.Value ? "ingreso" : "egreso",
            items, totales, voidedCount, message = items.Count == 0 ? "No hay movimientos en el período" : null
        });
    }
}
