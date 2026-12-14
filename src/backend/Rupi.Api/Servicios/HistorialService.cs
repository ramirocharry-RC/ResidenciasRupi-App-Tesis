using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>Filtros del historial (HU19). Las fechas son días de Córdoba, ambos inclusive.
/// Endpoint de la spec: GET /api/audit-log?from=&amp;to=&amp;userId=&amp;unitId= (más pagina y tamano).</summary>
public record HistorialFiltro(DateOnly? From, DateOnly? To, int? UserId, int? UnitId, int? Pagina, int? Tamano);

public class HistorialFiltroValidator : AbstractValidator<HistorialFiltro>
{
    /// <summary>Última fecha aceptada en los filtros (Estimado, HU19 sección 7): evita que `to=9999-12-31` desborde
    /// al sumarle un día (daba 500) y deja margen de sobra para un historial real.</summary>
    public static readonly DateOnly FechaMaxima = new(2100, 12, 31);

    public HistorialFiltroValidator()
    {
        RuleFor(x => x.From).LessThanOrEqualTo(FechaMaxima).When(x => x.From is not null)
            .WithMessage("La fecha desde no puede ser posterior al 31/12/2100");
        RuleFor(x => x.To).LessThanOrEqualTo(FechaMaxima).When(x => x.To is not null)
            .WithMessage("La fecha hasta no puede ser posterior al 31/12/2100");
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From is not null && x.To is not null)
            .WithMessage("La fecha hasta no puede ser anterior a la fecha desde");
        RuleFor(x => x.UserId).GreaterThan(0).When(x => x.UserId is not null).WithMessage("El usuario del filtro no es válido");
        RuleFor(x => x.UnitId).GreaterThan(0).When(x => x.UnitId is not null).WithMessage("La residencia del filtro no es válida");
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(1).When(x => x.Pagina is not null).WithMessage("La página debe ser 1 o mayor");
    }
}

/// <summary>
/// Lectura del historial de acciones (audit_log). Solo lee: audit_log es de solo agregado (ADR-006) y este servicio
/// no ofrece ninguna forma de modificar ni borrar un registro. La base guarda la hora en UTC; se muestra en hora de
/// Córdoba (Ingeniero jefe 13/12, Deducido/Estimado).
/// </summary>
public class HistorialService(RupiDbContext db)
{
    // Paginación simple, con los mismos valores que el helper común propuesto (PR de paginación, aún no en main): se puede unificar.
    public const int TamanoPorDefecto = 20;
    public const int TamanoMaximo = 100;
    public const string SinResultados = "No hay acciones registradas con esos filtros";

    private static readonly TimeZoneInfo Cordoba = ZonaCordoba();

    private static TimeZoneInfo ZonaCordoba()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Cordoba"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.CreateCustomTimeZone("Cordoba", TimeSpan.FromHours(-3), "Córdoba", "Córdoba"); }
    }

    /// <summary>Medianoche del día dado en Córdoba, expresada en UTC sin marca de zona (como la columna action_at).</summary>
    private static DateTime InicioDelDiaUtc(DateOnly dia) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), Cordoba), DateTimeKind.Unspecified);

    private static DateTimeOffset EnHoraDeCordoba(DateTime utc) =>
        TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)), Cordoba);

    public async Task<Resultado> Consultar(HistorialFiltro f)
    {
        var pagina = f.Pagina ?? 1;
        var tamano = Math.Clamp(f.Tamano ?? TamanoPorDefecto, 1, TamanoMaximo);

        var q = db.Auditoria.AsNoTracking();
        if (f.From is { } desde) { var d = InicioDelDiaUtc(desde); q = q.Where(a => a.ActionAt >= d); }
        if (f.To is { } hasta) { var h = InicioDelDiaUtc(hasta.AddDays(1)); q = q.Where(a => a.ActionAt < h); }
        if (f.UserId is { } usuario) q = q.Where(a => a.UserId == usuario);
        if (f.UnitId is { } unidad) q = q.Where(a => a.BusinessUnitId == unidad);

        var total = await q.CountAsync();
        var salto = (long)(pagina - 1) * tamano;
        var filas = salto >= total ? [] : await q
            .Join(db.Usuarios, a => a.UserId, u => u.Id, (a, u) => new { a, u.UserName })
            .OrderByDescending(x => x.a.ActionAt).ThenByDescending(x => x.a.Id)
            .Skip((int)salto).Take(tamano)
            .ToListAsync();

        var items = filas.Select(x =>
        {
            var (anterior, nuevo) = AntesYDespues(x.a.Detail);
            return new
            {
                id = x.a.Id,
                actionAt = EnHoraDeCordoba(x.a.ActionAt),
                userId = x.a.UserId,
                userName = x.UserName,
                action = x.a.Action,
                tableName = x.a.TableName,
                recordId = x.a.RecordId,
                businessUnitId = x.a.BusinessUnitId,
                valorAnterior = anterior,
                valorNuevo = nuevo,
                detalle = x.a.Detail,
            };
        }).ToList();

        return new Resultado(200, new { items, total, pagina, tamano, mensaje = total == 0 ? SinResultados : null });
    }

    /// <summary>Valor anterior y nuevo según la convención {"antes": ..., "despues": ...} del detalle (seed-test.sql).
    /// Si el detalle no la sigue (por ejemplo, las filas de HU01), quedan en null y se muestra el detalle tal cual.</summary>
    private static (JsonElement? anterior, JsonElement? nuevo) AntesYDespues(string? detalle)
    {
        if (string.IsNullOrWhiteSpace(detalle)) return (null, null);
        try
        {
            using var doc = JsonDocument.Parse(detalle);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return (null, null);
            JsonElement? Leer(string clave) => doc.RootElement.TryGetProperty(clave, out var v) ? v.Clone() : null;
            return (Leer("antes"), Leer("despues"));
        }
        catch (JsonException) { return (null, null); }
    }
}
