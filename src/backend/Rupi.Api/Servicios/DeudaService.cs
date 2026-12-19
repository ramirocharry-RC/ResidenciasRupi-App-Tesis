using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>HU03a (CU33): cuadro de deuda a una fecha y cumplimiento de mensualidades. El saldo sale de CuentaCorrienteService (una sola definición, ADR-012) cortado
/// en la fecha: lo posterior no cuenta. Solo lectura.</summary>
public class DeudaService(RupiDbContext db, CuentaCorrienteService cuenta)
{
    /// <summary>Interpreta la fecha del pedido («aaaa-mm-dd», entre 2000 y 2100, no futura). Devuelve el mensaje de error o null.</summary>
    public static string? LeerFecha(string? texto, out DateOnly fecha)
    {
        fecha = default;
        if (string.IsNullOrWhiteSpace(texto)) return "La fecha es obligatoria";
        if (!DateOnly.TryParseExact(texto.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)) return "La fecha no es válida (aaaa-mm-dd)";
        if (fecha.Year < 2000 || fecha.Year > 2100) return "La fecha debe estar entre los años 2000 y 2100";
        if (fecha > ReservaService.Hoy()) return "La fecha no puede ser futura";
        return null;
    }

    /// <summary>Deuda a la fecha: residentes activos y los dados de baja que todavía tienen saldo, con su saldo, estado (debe, al día o a favor) y observaciones
    /// hasta esa fecha, y la residencia de su cama ese día (se puede filtrar por residencia). Primero el que más debe. Los totales son de todo el informe, no de la página.</summary>
    public async Task<Resultado> Deuda(DateOnly fecha, int? unidadId, int pagina, int tamano)
    {
        if (unidadId is not null && !await db.Unidades.AnyAsync(u => u.Id == unidadId)) return new Resultado(404, new { mensaje = "La residencia no existe" });
        var totales = await cuenta.TotalesPorResidente(fecha);
        // Residencia de cada residente a esa fecha: la de su cama vigente ese día (sin cama vigente: ninguna).
        var camas = await (from a in db.AsignacionesDeCama.AsNoTracking()
                           where a.StartDate <= fecha && (a.EndDate == null || a.EndDate >= fecha)
                           join c in db.Camas.AsNoTracking() on a.BedId equals c.Id
                           join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id
                           join u in db.Unidades.AsNoTracking() on h.BusinessUnitId equals u.Id
                           orderby a.Id
                           select new { a.ResidentId, UnidadId = u.Id, u.Name }).ToListAsync();
        var unidadDe = camas.GroupBy(x => x.ResidentId).ToDictionary(g => g.Key, g => g.Last());
        var residentes = await db.Residentes.AsNoTracking().Select(r => new { r.Id, r.FirstName, r.LastName, r.IsActive }).ToListAsync();
        var filas = residentes
            .Select(r => { var (c, p) = totales.GetValueOrDefault(r.Id); var u = unidadDe.GetValueOrDefault(r.Id); return new { r.Id, Nombre = $"{r.FirstName} {r.LastName}", r.IsActive, Saldo = c - p, UnidadId = u?.UnidadId, UnidadNombre = u?.Name }; })
            .Where(r => r.IsActive || r.Saldo != 0)
            .Where(r => unidadId == null || r.UnidadId == unidadId)
            .OrderByDescending(r => r.Saldo).ThenBy(r => r.Nombre, StringComparer.Create(CultureInfo.GetCultureInfo("es-AR"), true)).ThenBy(r => r.Id).ToList();
        var pagina_ = filas.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        var ids = pagina_.Select(r => r.Id).ToList();
        var notas = await db.NotasResidente.AsNoTracking().Where(n => ids.Contains(n.ResidentId) && n.NoteDate <= fecha).OrderBy(n => n.NoteDate).ThenBy(n => n.Id).ToListAsync();
        var items = pagina_.Select(r => new
        {
            residentId = r.Id, residentName = r.Nombre, isActive = r.IsActive, unitId = r.UnidadId, unitName = r.UnidadNombre, balance = r.Saldo,
            status = r.Saldo > 0 ? "debe" : r.Saldo < 0 ? "a_favor" : "al_dia",
            observations = notas.Where(n => n.ResidentId == r.Id).Select(n => new { date = n.NoteDate, text = n.Text, isDebtDetail = n.IsDebtDetail, amount = n.Amount }).ToList()
        }).ToList();
        return new Resultado(200, new
        {
            date = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), items, total = filas.Count,
            debtors = filas.Count(r => r.Saldo > 0), totalDebt = filas.Where(r => r.Saldo > 0).Sum(r => r.Saldo), pagina, tamano
        });
    }

    /// <summary>Cumplimiento de mensualidades (reporte 2): por residente con cuota del mes de la fecha, si a esa fecha tenía aplicado el importe de la cuota con
    /// cobros no anulados hechos hasta ella.</summary>
    public async Task<Resultado> Cumplimiento(DateOnly fecha, int pagina, int tamano)
    {
        var periodo = new DateOnly(fecha.Year, fecha.Month, 1);
        var cuotas = await (from f in db.CuotasMensuales.AsNoTracking()
                            where f.Period == periodo && f.ConceptType == "cuota"
                            join r in db.Residentes.AsNoTracking() on f.ResidentId equals r.Id
                            select new { f.Id, f.ResidentId, r.FirstName, r.LastName, r.IsActive, f.Amount }).ToListAsync();
        var idsCuotas = cuotas.Select(c => c.Id).ToList();
        var aplicado = await (from a in db.AplicacionesPago.AsNoTracking()
                              where idsCuotas.Contains(a.MonthlyFeeId)
                              join m in db.MovimientosCaja.AsNoTracking() on a.CashMovementId equals m.Id
                              where !m.IsVoided && m.MovementDate <= fecha
                              group a by a.MonthlyFeeId into g
                              select new { Id = g.Key, Total = g.Sum(x => x.AppliedAmount) }).ToDictionaryAsync(x => x.Id, x => x.Total);
        var filas = cuotas.Select(c => new { c.ResidentId, Nombre = $"{c.FirstName} {c.LastName}", c.IsActive, c.Amount, Pagado = aplicado.GetValueOrDefault(c.Id) })
            .OrderBy(c => c.Nombre, StringComparer.Create(CultureInfo.GetCultureInfo("es-AR"), true)).ThenBy(c => c.ResidentId).ToList();
        var items = filas.Skip((pagina - 1) * tamano).Take(tamano)
            .Select(c => new { residentId = c.ResidentId, residentName = c.Nombre, isActive = c.IsActive, amount = c.Amount, applied = c.Pagado, paid = c.Pagado >= c.Amount }).ToList();
        return new Resultado(200, new
        {
            date = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), period = fecha.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            items, total = filas.Count, paidCount = filas.Count(c => c.Pagado >= c.Amount), pagina, tamano
        });
    }
}
