using FluentValidation;

namespace Rupi.Api.Servicios;

public record CrearUnidadRequest(string? Name, string? UnitType);

/// <summary>HU12a: nombre obligatorio (hasta 100 caracteres, como business_units.name) y tipo residencia o kiosco
/// (restricción ck_unit_type de schema.sql).</summary>
public class CrearUnidadValidator : AbstractValidator<CrearUnidadRequest>
{
    public static readonly string[] Tipos = ["residencia", "kiosco"];

    public CrearUnidadValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre es obligatorio")
            .Must(n => n is null || n.Trim().Length <= 100).WithMessage("El nombre admite hasta 100 caracteres")
            .Must(n => n is null || !n.Any(char.IsControl)).WithMessage("El nombre tiene caracteres no permitidos");
        RuleFor(x => x.UnitType).NotEmpty().WithMessage("El tipo es obligatorio")
            .Must(t => t is null || Tipos.Contains(t)).WithMessage("El tipo debe ser residencia o kiosco");
    }
}
