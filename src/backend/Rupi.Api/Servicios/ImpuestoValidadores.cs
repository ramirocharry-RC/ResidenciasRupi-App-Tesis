using FluentValidation;

namespace Rupi.Api.Servicios;

public record CrearImpuestoServicioRequest(int? BusinessUnitId, string? Name, string? ServiceType);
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
