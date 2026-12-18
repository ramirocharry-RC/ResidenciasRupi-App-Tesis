using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>HU07a: cualquier día del mes sirve (se toma el mes). Años razonables, para no generar cuotas de 0001 o 9999.</summary>
public record GenerarCuotasRequest(DateOnly? Period);
/// <summary>HU08: el concepto y el vencimiento de una cuota pendiente se pueden corregir.</summary>
public record EditarCuotaRequest(DateOnly? DueDate, string? Concept);

public class GenerarCuotasValidator : AbstractValidator<GenerarCuotasRequest>
{
    public GenerarCuotasValidator()
    {
        RuleFor(x => x.Period).NotNull().WithMessage("El período es obligatorio")
            .Must(p => p is null || (p.Value.Year >= 2000 && p.Value.Year <= 2100)).WithMessage("El período debe estar entre los años 2000 y 2100");
    }
}

public class EditarCuotaValidator : AbstractValidator<EditarCuotaRequest>
{
    public EditarCuotaValidator()
    {
        RuleFor(x => x.DueDate).NotNull().WithMessage("El vencimiento es obligatorio").EnRangoDeFechas("El vencimiento");
        RuleFor(x => x.Concept).Must(c => !string.IsNullOrWhiteSpace(c)).WithMessage("El concepto es obligatorio")
            .Must(c => c is null || c.Trim().Length <= 80).WithMessage("El concepto admite hasta 80 caracteres")
            .Must(c => c is null || !c.Any(char.IsControl)).WithMessage("El concepto tiene caracteres no permitidos");
    }
}

/// <summary>HU02b: cambia el valor de la cuota de la ficha de todos los residentes ACTIVOS que hoy tienen `CurrentAmount`.
/// `ExpectedIds` son los ids del listado previo: es la confirmación por identidad; si el conjunto actual no es exactamente ese, no se actualiza.</summary>
public record ActualizarCuotasEnBloqueRequest(decimal? CurrentAmount, decimal? NewAmount, int[]? ExpectedIds, string? Period = null);

public class ActualizarCuotasEnBloqueValidator : AbstractValidator<ActualizarCuotasEnBloqueRequest>
{
    public ActualizarCuotasEnBloqueValidator()
    {
        RuleFor(x => x.CurrentAmount).NotNull().WithMessage("El valor actual de la cuota es obligatorio")
            .Must(c => c is null || (c > 0 && c <= AltaResidenteValidator.CuotaMaxima && decimal.Round(c.Value, 2) == c.Value))
            .WithMessage("El valor actual de la cuota no es válido (mayor a 0, hasta 2 decimales)");
        RuleFor(x => x.NewAmount).NotNull().WithMessage("El valor nuevo de la cuota es obligatorio")
            .GreaterThan(0).WithMessage("El valor nuevo de la cuota debe ser mayor a 0")
            .LessThanOrEqualTo(AltaResidenteValidator.CuotaMaxima).WithMessage("El valor nuevo de la cuota es demasiado grande")
            .Must(c => c is null || decimal.Round(c.Value, 2) == c.Value).WithMessage("El valor nuevo de la cuota admite hasta 2 decimales");
        RuleFor(x => x.NewAmount).Must((x, n) => n is null || x.CurrentAmount is null || n != x.CurrentAmount)
            .WithMessage("El valor nuevo es igual al actual: no hay nada que actualizar");
        RuleFor(x => x.Period).NotEmpty().WithMessage("El período es obligatorio")
            .Must(p => string.IsNullOrEmpty(p) || PeriodoEnBloque.Leer(p) is not null).WithMessage("El período no es válido (aaaa-mm-dd, años 2000 a 2100)");
        RuleFor(x => x.ExpectedIds).NotNull().WithMessage("Falta confirmar los residentes del listado previo")
            .Must(i => i is null || i.All(v => v > 0) && i.Distinct().Count() == i.Length).WithMessage("Los residentes del listado previo no son válidos")
            .Must(i => i is null || i.Length <= 5000).WithMessage("El listado previo es demasiado grande");
    }
}

/// <summary>Período de HU02b: una fecha aaaa-mm-dd (cualquier día del mes), años 2000 a 2100; devuelve el primer día del mes.</summary>
public static class PeriodoEnBloque
{
    public static DateOnly? Leer(string? texto)
    {
        if (!DateOnly.TryParseExact(texto, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) || d.Year < 2000 || d.Year > 2100) return null;
        return new DateOnly(d.Year, d.Month, 1);
    }
}
