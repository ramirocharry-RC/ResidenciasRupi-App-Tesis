using FluentValidation;

namespace Rupi.Api.Servicios;

public record CrearImpuestoServicioRequest(int? BusinessUnitId, string? Name, string? ServiceType);
/// <summary>HU09c: pago de un cargo. La unidad de gestión es obligatoria (la pantalla ofrece la del servicio, editable); el concepto es opcional (por omisión «Pago Luz 03/2027»).</summary>
public record PagarCargoRequest(int? BusinessUnitId, int? CashOperationId, int? CurrencyId, DateOnly? PaymentDate, decimal? Amount,
    int? BankAccountId, string? ReceiptNumber, string? PaidTo, string? Observations);
public record CargarPeriodoRequest(DateOnly? Period, DateOnly? DueDate, decimal? Amount, bool ConfirmarImporteCero = false);

/// <summary>HU09a: unidad de gestión por defecto obligatoria, nombre obligatorio (hasta 100 caracteres, como tax_services.name)
/// y tipo impuesto o servicio (restricción ck_service_type de schema.sql).</summary>
public class CrearImpuestoServicioValidator : AbstractValidator<CrearImpuestoServicioRequest>
{
    public static readonly string[] Tipos = ["impuesto", "servicio"];

    public CrearImpuestoServicioValidator()
    {
        RuleFor(x => x.BusinessUnitId).NotNull().WithMessage("La unidad de gestión es obligatoria");
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre es obligatorio")
            .Must(n => n is null || n.Trim().Length <= 100).WithMessage("El nombre admite hasta 100 caracteres")
            .Must(n => n is null || !n.Any(char.IsControl)).WithMessage("El nombre tiene caracteres no permitidos");
        RuleFor(x => x.ServiceType).NotEmpty().WithMessage("El tipo es obligatorio")
            .Must(t => t is null || Tipos.Contains(t)).WithMessage("El tipo debe ser impuesto o servicio");
    }
}

/// <summary>HU09b: período, vencimiento e importe obligatorios (columnas NOT NULL de tax_service_charges).
/// El importe va en pesos con hasta 2 decimales (numeric(12,2)) y no puede ser negativo (Deducido).</summary>
public class CargarPeriodoValidator : AbstractValidator<CargarPeriodoRequest>
{
    public CargarPeriodoValidator()
    {
        RuleFor(x => x.Period).NotNull().WithMessage("El período es obligatorio").EnRangoDeFechas("El período");
        RuleFor(x => x.DueDate).NotNull().WithMessage("El vencimiento es obligatorio").EnRangoDeFechas("El vencimiento");
        RuleFor(x => x.DueDate).Must((x, v) => v is null || x.Period is null || v >= x.Period)
            .WithMessage("El vencimiento no puede ser anterior al período");
        RuleFor(x => x.Amount).NotNull().WithMessage("El importe es obligatorio")
            .GreaterThanOrEqualTo(0).WithMessage("El importe no puede ser negativo")
            .PrecisionScale(12, 2, true).WithMessage("El importe admite hasta 10 enteros y 2 decimales");
    }
}

/// <summary>HU09c: mismos límites que el alta de un movimiento de caja (HU04): importe mayor que cero con hasta 2 decimales y 10 enteros, fecha entre 2000 y 2100 y
/// hasta un año hacia adelante, y los largos de cash_movements.</summary>
public class PagarCargoValidator : AbstractValidator<PagarCargoRequest>
{
    public PagarCargoValidator()
    {
        RuleFor(x => x.BusinessUnitId).NotNull().WithMessage("La unidad de gestión es obligatoria");
        RuleFor(x => x.CashOperationId).NotNull().WithMessage("La operación es obligatoria");
        RuleFor(x => x.CurrencyId).NotNull().WithMessage("La moneda es obligatoria");
        RuleFor(x => x.PaymentDate).NotNull().WithMessage("La fecha de pago es obligatoria")
            .EnRangoDeFechas("La fecha de pago")
            .Must(f => f is null || f.Value <= ReservaService.Hoy().AddYears(1)).WithMessage("La fecha de pago no puede ser futura más allá de un año");
        RuleFor(x => x.Amount).NotNull().WithMessage("El importe es obligatorio")
            .GreaterThan(0).WithMessage("El importe debe ser mayor que cero")
            .PrecisionScale(12, 2, true).WithMessage("El importe admite hasta 10 enteros y 2 decimales");
        RuleFor(x => x.Observations).Must(t => t is null || t.Trim().Length <= 500).WithMessage("El concepto admite hasta 500 caracteres");
        RuleFor(x => x.ReceiptNumber).Must(t => t is null || t.Trim().Length <= 20).WithMessage("El nº de planilla admite hasta 20 caracteres");
        RuleFor(x => x.PaidTo).Must(t => t is null || t.Trim().Length <= 100).WithMessage("\"Pagar a\" admite hasta 100 caracteres");
    }
}
