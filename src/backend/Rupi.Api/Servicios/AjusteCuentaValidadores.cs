using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>HU15: un descuento o un interés cargado a mano en la cuenta corriente. `Kind` es «descuento» o «interes»; sin `Date` vale hoy (Córdoba).</summary>
public record AjusteCuentaRequest(string? Kind, decimal? Amount, string? Concept, DateOnly? Date);

/// <summary>Reglas de forma: tipo válido, importe mayor que cero con 2 decimales y 10 enteros (numeric(12,2)), concepto obligatorio de hasta 80 caracteres
/// (resident_account_entries.concept) y fecha entre 2000 y 2100, hasta hoy más un año. Que un descuento no supere la deuda lo verifica AjusteCuentaService.</summary>
public class AjusteCuentaValidator : AbstractValidator<AjusteCuentaRequest>
{
    public const int ConceptoMaximo = 80;

    public AjusteCuentaValidator()
    {
        RuleFor(x => x.Kind).Must(k => k is "descuento" or "interes").WithMessage("Elegí si es un descuento o un interés");
        RuleFor(x => x.Amount).NotNull().WithMessage("El importe es obligatorio")
            .GreaterThan(0).WithMessage("El importe debe ser mayor que cero")
            .PrecisionScale(12, 2, true).WithMessage("El importe admite hasta 10 enteros y 2 decimales");
        RuleFor(x => x.Concept).Must(c => !string.IsNullOrWhiteSpace(c)).WithMessage("El concepto es obligatorio")
            .Must(c => c is null || c.Trim().Length <= ConceptoMaximo).WithMessage($"El concepto admite hasta {ConceptoMaximo} caracteres");
        RuleFor(x => x.Date).EnRangoDeFechas("La fecha")
            .Must(f => f is null || f.Value <= ReservaService.Hoy().AddYears(1)).WithMessage("La fecha no puede ser futura más allá de un año");
    }
}
