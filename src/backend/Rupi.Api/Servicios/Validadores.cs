using FluentValidation;

namespace Rupi.Api.Servicios;

public record CrearUsuarioRequest(string? UserName, string? Password);
public record LoginRequest(string? UserName, string? Password);
public record PermisoRequest(string? ModuleCode, bool CanView, bool CanModify);

/// <summary>Reglas de entrada (spec E1, ingeniero jefe 13/12, Estimado): user_name hasta 20 caracteres (Ramiro 13/12);
/// contraseña de 12 o más caracteres y fuera de la lista de claves comunes (OWASP ASVS 6.2.1, NIST SP 800-63B rev. 4).</summary>
public class CrearUsuarioValidator : AbstractValidator<CrearUsuarioRequest>
{
    public CrearUsuarioValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().WithMessage("El nombre de usuario es obligatorio")
            .MaximumLength(20).WithMessage("El nombre de usuario admite hasta 20 caracteres")
            .Must(n => n is null || !n.Any(char.IsControl)).WithMessage("El nombre de usuario tiene caracteres no permitidos");
        RuleFor(x => x.Password).NotEmpty().WithMessage("La contraseña es obligatoria")
            .MinimumLength(12).WithMessage("La contraseña debe tener al menos 12 caracteres")
            .MaximumLength(128).WithMessage("La contraseña admite hasta 128 caracteres")
            .Must(p => !ClavesComunes.Contiene(p!)).WithMessage("Esa contraseña es muy común: elegí otra");
    }
}

/// <summary>Claves comunes rechazadas (lista corta inicial, Estimado; se amplía con una lista pública si hace falta).</summary>
public static class ClavesComunes
{
    private static readonly HashSet<string> Lista = new(StringComparer.OrdinalIgnoreCase)
    {
        "password1234", "password12345", "123456789012", "1234567890123", "qwertyuiop12", "qwertyuiopas",
        "contrasena123", "contrasena1234", "administrador", "administrador1", "iloveyou1234", "abcdefghijkl",
        "letmein12345", "welcome12345", "000000000000", "111111111111", "123123123123", "passwordpassword",
        "residencias1", "residenciasrupi", "rupi12345678", "admin1234567",
    };

    public static bool Contiene(string clave) => Lista.Contains(clave);
}

public class PermisoValidator : AbstractValidator<PermisoRequest>
{
    public PermisoValidator()
    {
        RuleFor(x => x.ModuleCode).NotEmpty().WithMessage("El módulo es obligatorio")
            .MaximumLength(30).WithMessage("El código de módulo admite hasta 30 caracteres");
    }
}
