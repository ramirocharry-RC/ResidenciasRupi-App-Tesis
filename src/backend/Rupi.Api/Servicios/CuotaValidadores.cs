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
/// `ExpectedCount` es la cantidad que se vio en el listado previo: es la confirmación; si la lista cambió, no se actualiza.</summary>
public record ActualizarCuotasEnBloqueRequest(decimal? CurrentAmount, decimal? NewAmount, int? ExpectedCount);

public class ActualizarCuotasEnBloqueValidator : AbstractValidator<ActualizarCuotasEnBloqueRequest>
{
    public ActualizarCuotasEnBloqueValidator()
    {
        RuleFor(x => x.CurrentAmount).NotNull().WithMessage("El valor actual de la cuota es obligatorio")
            .Must(c => c is null || (c >= 0 && c <= AltaResidenteValidator.CuotaMaxima && decimal.Round(c.Value, 2) == c.Value))
            .WithMessage("El valor actual de la cuota no es válido (0 o más, hasta 2 decimales)");
        RuleFor(x => x.NewAmount).NotNull().WithMessage("El valor nuevo de la cuota es obligatorio")
            .GreaterThan(0).WithMessage("El valor nuevo de la cuota debe ser mayor a 0")
            .LessThanOrEqualTo(AltaResidenteValidator.CuotaMaxima).WithMessage("El valor nuevo de la cuota es demasiado grande")
            .Must(c => c is null || decimal.Round(c.Value, 2) == c.Value).WithMessage("El valor nuevo de la cuota admite hasta 2 decimales");
        RuleFor(x => x.NewAmount).Must((x, n) => n is null || x.CurrentAmount is null || n != x.CurrentAmount)
            .WithMessage("El valor nuevo es igual al actual: no hay nada que actualizar");
        RuleFor(x => x.ExpectedCount).NotNull().WithMessage("Falta confirmar la cantidad de residentes del listado previo")
            .GreaterThanOrEqualTo(0).WithMessage("La cantidad de residentes no es válida");
    }
}
