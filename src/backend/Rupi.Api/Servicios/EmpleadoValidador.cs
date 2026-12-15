using FluentValidation;

namespace Rupi.Api.Servicios;

public record EmpleadoRequest(string? FirstName, string? LastName, string? DocumentNumber, string? Phone, string? Position);

/// <summary>Reglas de entrada de la ficha de empleado (spec HU16, sección 7, Deducido del PDF p. 97): nombre y apellido
/// obligatorios; documento, teléfono y cargo opcionales. Largos máximos según src/db/schema.sql (tabla employees).</summary>
public class EmpleadoValidator : AbstractValidator<EmpleadoRequest>
{
    public EmpleadoValidator()
    {
        RuleFor(x => x.FirstName).Must(Cargado).WithMessage("El nombre es obligatorio")
            .MaximumLength(60).WithMessage("El nombre admite hasta 60 caracteres").Must(SinControl).WithMessage(NoPermitidos);
        RuleFor(x => x.LastName).Must(Cargado).WithMessage("El apellido es obligatorio")
            .MaximumLength(60).WithMessage("El apellido admite hasta 60 caracteres").Must(SinControl).WithMessage(NoPermitidos);
        RuleFor(x => x.DocumentNumber).MaximumLength(20).WithMessage("El documento admite hasta 20 caracteres")
            .Must(SinControl).WithMessage(NoPermitidos)
            .Must(t => string.IsNullOrWhiteSpace(t) || Documento.Normalizar(t) is not null).WithMessage("El documento debe tener números");
        RuleFor(x => x.Phone).MaximumLength(30).WithMessage("El teléfono admite hasta 30 caracteres")
            .Must(SinControl).WithMessage(NoPermitidos);
        RuleFor(x => x.Position).MaximumLength(60).WithMessage("El cargo admite hasta 60 caracteres")
            .Must(SinControl).WithMessage(NoPermitidos);
    }

    private const string NoPermitidos = "El campo tiene caracteres no permitidos";
    private static bool SinControl(string? t) => t is null || !t.Any(char.IsControl);
    private static bool Cargado(string? t) => !string.IsNullOrWhiteSpace(t);
}

/// <summary>El DNI se guarda y se compara solo con dígitos: "4.192.420", "4-192-420" y "4192420" son el mismo documento.</summary>
public static class Documento
{
    /// <summary>Solo los dígitos del texto; null si no hay ninguno (vacío o sin números).</summary>
    public static string? Normalizar(string? texto)
    {
        var d = new string((texto ?? "").Where(char.IsAsciiDigit).ToArray());
        return d.Length == 0 ? null : d;
    }
}
