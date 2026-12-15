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
