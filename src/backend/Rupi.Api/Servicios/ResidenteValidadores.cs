using System.Text.RegularExpressions;
using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>Ficha del alta (SSD 03): datos personales, valor de la cuota, cama y fecha de ingreso.</summary>
/// <summary>HU11: confirmarDeuda acepta dar de baja con saldo pendiente (después del aviso).</summary>
public record BajaResidenteRequest(bool ConfirmarDeuda = false);

public record AltaResidenteRequest(string? FirstName, string? LastName, string? DocumentNumber, string? Phone, string? Email,
    decimal? MonthlyFeeAmount, int? BedId, DateOnly? StartDate);

/// <summary>
/// HU06b (spec, sección 7, Deducido del PDF p. 97): obligatorios nombre, apellido y valor de cuota; documento, teléfono y
/// email opcionales, con formato válido si se cargan (formatos: Estimado). Cama y fecha de ingreso: obligatorias por el SSD 03.
/// Largos y precisión: los de src/db/schema.sql (residents). También se valida en el formulario de Angular.
/// </summary>
public partial class AltaResidenteValidator : AbstractValidator<AltaResidenteRequest>
{
    /// <summary>numeric(12,2): hasta 9.999.999.999,99.</summary>
    public const decimal CuotaMaxima = 9_999_999_999.99m;

    public AltaResidenteValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().WithMessage("El nombre es obligatorio")
            .Must(s => s is null || s.Trim().Length <= 60).WithMessage("El nombre admite hasta 60 caracteres")
            .Must(SinControl).WithMessage("El nombre tiene caracteres no permitidos");
        RuleFor(x => x.LastName).NotEmpty().WithMessage("El apellido es obligatorio")
            .Must(s => s is null || s.Trim().Length <= 60).WithMessage("El apellido admite hasta 60 caracteres")
            .Must(SinControl).WithMessage("El apellido tiene caracteres no permitidos");
        RuleFor(x => x.MonthlyFeeAmount).NotNull().WithMessage("El valor de la cuota es obligatorio")
            .GreaterThanOrEqualTo(0).WithMessage("El valor de la cuota no puede ser negativo")
            .LessThanOrEqualTo(CuotaMaxima).WithMessage("El valor de la cuota es demasiado grande")
            .Must(c => c is null || decimal.Round(c.Value, 2) == c.Value).WithMessage("El valor de la cuota admite hasta 2 decimales");
        RuleFor(x => x.BedId).NotNull().WithMessage("Elegí la cama");
        RuleFor(x => x.StartDate).NotNull().WithMessage("La fecha de ingreso es obligatoria").EnRangoDeFechas("La fecha de ingreso");

        When(x => !string.IsNullOrWhiteSpace(x.DocumentNumber), () =>
            RuleFor(x => x.DocumentNumber!).Must(s => s.Trim().Length <= 20).WithMessage("El documento admite hasta 20 caracteres")
                .Must(s => Documento().IsMatch(s.Trim())).WithMessage("El documento solo admite letras, números, puntos y guiones"));
        When(x => !string.IsNullOrWhiteSpace(x.Phone), () =>
            RuleFor(x => x.Phone!).Must(s => s.Trim().Length <= 30).WithMessage("El teléfono admite hasta 30 caracteres")
                .Must(s => Telefono().IsMatch(s.Trim()) && s.Count(char.IsAsciiDigit) >= 6)
                .WithMessage("El teléfono solo admite números, espacios, +, guiones y paréntesis (al menos 6 números)"));
        When(x => !string.IsNullOrWhiteSpace(x.Email), () =>
            RuleFor(x => x.Email!).Must(s => s.Trim().Length <= 120).WithMessage("El email admite hasta 120 caracteres")
                .Must(SinControl).WithMessage("El email tiene caracteres no permitidos")
                .Must(s => Email().IsMatch(s.Trim())).WithMessage("El email no tiene un formato válido"));
    }

    private static bool SinControl(string? s) => s is null || !s.Any(char.IsControl);

    [GeneratedRegex(@"^[A-Za-z0-9.\-]+$")]
    private static partial Regex Documento();

    [GeneratedRegex(@"^[0-9+()\- ]+$")]
    private static partial Regex Telefono();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Email();
}
