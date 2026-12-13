using FluentValidation;

namespace Rupi.Api.Servicios;

public record CrearUsuarioRequest(string? UserName, string? Password);
public record LoginRequest(string? UserName, string? Password);
public record PermisoRequest(string? ModuleCode, bool CanView, bool CanModify);

/// <summary>Reglas de entrada. user_name hasta 20 caracteres (decisión de Ramiro 13/12);
/// contraseña de 8 o más caracteres con letra y número (Estimado: reglas exactas pendientes).</summary>
public class CrearUsuarioValidator : AbstractValidator<CrearUsuarioRequest>
{
    public CrearUsuarioValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().WithMessage("El nombre de usuario es obligatorio")
            .MaximumLength(20).WithMessage("El nombre de usuario admite hasta 20 caracteres");
        RuleFor(x => x.Password).NotEmpty().WithMessage("La contraseña es obligatoria")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres")
            .Matches("[A-Za-z]").WithMessage("La contraseña debe tener al menos una letra")
            .Matches("[0-9]").WithMessage("La contraseña debe tener al menos un número");
    }
}

public class PermisoValidator : AbstractValidator<PermisoRequest>
{
    public PermisoValidator()
    {
        RuleFor(x => x.ModuleCode).NotEmpty().WithMessage("El módulo es obligatorio")
            .MaximumLength(30).WithMessage("El código de módulo admite hasta 30 caracteres");
    }
}
