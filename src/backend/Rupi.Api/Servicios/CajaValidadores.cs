using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>HU04: cuerpo de alta y de edición de un movimiento. El concepto va en observations (obligatorio en la pantalla).
/// residentId solo se usa en la seña.</summary>
public record MovimientoCajaRequest(int? BusinessUnitId, int? CashOperationId, int? CurrencyId, DateOnly? MovementDate, decimal? Amount,
    int? BankAccountId, string? ReceiptNumber, string? PaidTo, string? Observations, int? ResidentId);

/// <summary>AC4 (obligatorios: unidad, operación, moneda, fecha, importe y concepto) y AC10 (importe mayor que cero, hasta 2 decimales
/// y 10 enteros: numeric(12,2)). Los largos son los de cash_movements (schema.sql).</summary>
public class MovimientoCajaValidator : AbstractValidator<MovimientoCajaRequest>
{
    public MovimientoCajaValidator()
    {
        RuleFor(x => x.BusinessUnitId).NotNull().WithMessage("La unidad de gestión es obligatoria");
        RuleFor(x => x.CashOperationId).NotNull().WithMessage("La operación es obligatoria");
        RuleFor(x => x.CurrencyId).NotNull().WithMessage("La moneda es obligatoria");
        RuleFor(x => x.MovementDate).NotNull().WithMessage("La fecha es obligatoria")
            .EnRangoDeFechas("La fecha")
            // Tope de un año hacia adelante: Estimado (la spec no lo fija). El rótulo va acá y no en el mensaje que ve la persona.
            .Must(f => f is null || f.Value <= ReservaService.Hoy().AddYears(1)).WithMessage("La fecha no puede ser futura más allá de un año");
        RuleFor(x => x.Amount).NotNull().WithMessage("El importe es obligatorio")
            .GreaterThan(0).WithMessage("El importe debe ser mayor que cero")
            .PrecisionScale(12, 2, true).WithMessage("El importe admite hasta 10 enteros y 2 decimales");
        RuleFor(x => x.Observations).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("El concepto es obligatorio")
            .Must(t => t is null || t.Trim().Length <= 500).WithMessage("El concepto admite hasta 500 caracteres");
        RuleFor(x => x.ReceiptNumber).Must(t => t is null || t.Trim().Length <= 20).WithMessage("El nº de planilla admite hasta 20 caracteres");
        RuleFor(x => x.PaidTo).Must(t => t is null || t.Trim().Length <= 100).WithMessage("\"Pagar a\" admite hasta 100 caracteres");
    }
}
