using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>HU07b1: cuerpo de una cobranza. `Period` es cualquier día del mes que se cobra (se guarda en el concepto del asiento: la tabla no tiene columna de período).
/// La moneda y la unidad de gestión son obligatorias y las manda la pantalla (la unidad propuesta es la de la cama actual).</summary>
public record CobranzaRequest(int? BusinessUnitId, int? CashOperationId, int? CurrencyId, DateOnly? MovementDate, DateOnly? Period,
    decimal? Amount, int? BankAccountId, string? ReceiptNumber, string? Observations);

/// <summary>Reglas de forma: obligatorios, fechas entre 2000 y 2100 (la del movimiento, hasta hoy más un año), importe mayor que cero con 2 decimales y 10 enteros
/// (numeric(12,2)), y los largos de cash_movements. Lo que depende del catálogo se verifica en CobranzaService.</summary>
public class CobranzaValidator : AbstractValidator<CobranzaRequest>
{
    public CobranzaValidator()
    {
        RuleFor(x => x.BusinessUnitId).NotNull().WithMessage("La unidad de gestión es obligatoria");
        RuleFor(x => x.CashOperationId).NotNull().WithMessage("La operación es obligatoria");
        RuleFor(x => x.CurrencyId).NotNull().WithMessage("La moneda es obligatoria");
        RuleFor(x => x.MovementDate).NotNull().WithMessage("La fecha es obligatoria")
            .EnRangoDeFechas("La fecha")
            .Must(f => f is null || f.Value <= ReservaService.Hoy().AddYears(1)).WithMessage("La fecha no puede ser futura más allá de un año");
        RuleFor(x => x.Period).NotNull().WithMessage("El período es obligatorio").EnRangoDeFechas("El período");
        RuleFor(x => x.Amount).NotNull().WithMessage("El importe es obligatorio")
            .GreaterThan(0).WithMessage("El importe debe ser mayor que cero")
            .PrecisionScale(12, 2, true).WithMessage("El importe admite hasta 10 enteros y 2 decimales");
        RuleFor(x => x.ReceiptNumber).Must(t => t is null || t.Trim().Length <= 20).WithMessage("El nº de planilla admite hasta 20 caracteres");
        RuleFor(x => x.Observations).Must(t => t is null || t.Trim().Length <= 500).WithMessage("Las observaciones admiten hasta 500 caracteres");
    }
}
