using System.Text.RegularExpressions;
using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>Ficha del alta (SSD 03): datos personales, valor de la cuota, cama y fecha de ingreso.</summary>
/// <summary>HU11: confirmarDeuda acepta dar de baja con saldo pendiente (después del aviso).</summary>
public record BajaResidenteRequest(bool ConfirmarDeuda = false);

/// <summary>HU06c: observación del residente. Con isDebtDetail lleva importe; sin él, no.</summary>
public record NotaResidenteRequest(DateOnly? NoteDate, string? Text, bool IsDebtDetail, decimal? Amount);

public class NotaResidenteValidator : AbstractValidator<NotaResidenteRequest>
{
    /// <summary>Largo máximo del texto (Estimado): el esquema no lo limita, el sistema sí (D12).</summary>
    public const int TextoMaximo = 500;

    public NotaResidenteValidator()
    {
        RuleFor(x => x.NoteDate).NotNull().WithMessage("La fecha de la observación es obligatoria").EnRangoDeFechas("La fecha de la observación");
        RuleFor(x => x.Text).NotEmpty().WithMessage("El texto de la observación es obligatorio")
            .Must(s => s is null || s.Trim().Length <= TextoMaximo).WithMessage($"La observación admite hasta {TextoMaximo} caracteres")
            .Must(s => s is null || !s.Any(c => char.IsControl(c) && c is not '\n' and not '\r')).WithMessage("La observación tiene caracteres no permitidos");
        When(x => x.IsDebtDetail, () =>
            RuleFor(x => x.Amount).NotNull().WithMessage("El importe de la deuda es obligatorio")
                .GreaterThan(0).WithMessage("El importe de la deuda debe ser mayor a 0")
                .LessThanOrEqualTo(AltaResidenteValidator.CuotaMaxima).WithMessage("El importe de la deuda es demasiado grande")
                .Must(c => c is null || decimal.Round(c.Value, 2) == c.Value).WithMessage("El importe de la deuda admite hasta 2 decimales"));
        When(x => !x.IsDebtDetail, () =>
            RuleFor(x => x.Amount).Null().WithMessage("Solo un detalle de deuda lleva importe"));
    }
}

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
