using FluentValidation;

namespace Rupi.Api.Servicios;

// Pedidos de Configuración (HU17a, HU17b). Largos máximos como en src/db/schema.sql.
public record CrearGrupoRequest(string? Name, bool? IsHeader, bool? IsIncome);
public record EditarGrupoRequest(string? Name, bool? IsHeader, bool? IsIncome, bool? IsActive);
public record CrearOperacionRequest(int CashOperationGroupId, string? Name, bool? IsCash);
public record EditarOperacionRequest(int CashOperationGroupId, string? Name, bool? IsCash, bool? IsActive);
public record MonedaRequest(string? Code, string? Name);
public record CrearCuentaBancariaRequest(string? Name);
public record EditarCuentaBancariaRequest(string? Name, bool? IsActive);

internal static class ReglasDeTexto
{
    public static IRuleBuilderOptions<T, string?> Nombre<T>(this IRuleBuilder<T, string?> r, string que, int largo) =>
        r.Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage($"El nombre {que} es obligatorio")
            .Must(n => n is null || n.Trim().Length <= largo).WithMessage($"El nombre {que} admite hasta {largo} caracteres")
            .Must(n => n is null || !n.Any(char.IsControl)).WithMessage($"El nombre {que} tiene caracteres no permitidos");
}

public class CrearGrupoValidator : AbstractValidator<CrearGrupoRequest>
{
    public CrearGrupoValidator()
    {
        RuleFor(x => x.Name).Nombre("del grupo", 100);
        RuleFor(x => x.IsIncome).NotNull().WithMessage("Indicá si el grupo es de ingreso o de egreso");
    }
}

public class EditarGrupoValidator : AbstractValidator<EditarGrupoRequest>
{
    public EditarGrupoValidator()
    {
        RuleFor(x => x.Name).Nombre("del grupo", 100);
        // En la edición la cabecera es obligatoria: si faltara, el servicio la pisaría con false (revisión QA del PR #33).
        RuleFor(x => x.IsHeader).NotNull().WithMessage("Indicá si el grupo es cabecera");
        RuleFor(x => x.IsIncome).NotNull().WithMessage("Indicá si el grupo es de ingreso o de egreso");
        RuleFor(x => x.IsActive).NotNull().WithMessage("Indicá si el grupo está activo");
    }
}

public class CrearOperacionValidator : AbstractValidator<CrearOperacionRequest>
{
    public CrearOperacionValidator()
    {
        RuleFor(x => x.CashOperationGroupId).GreaterThan(0).WithMessage("Elegí el grupo de la operación");
        RuleFor(x => x.Name).Nombre("de la operación", 100);
        RuleFor(x => x.IsCash).NotNull().WithMessage("Indicá si la operación es en efectivo");
    }
}

public class EditarOperacionValidator : AbstractValidator<EditarOperacionRequest>
{
    public EditarOperacionValidator()
    {
        RuleFor(x => x.CashOperationGroupId).GreaterThan(0).WithMessage("Elegí el grupo de la operación");
        RuleFor(x => x.Name).Nombre("de la operación", 100);
        RuleFor(x => x.IsCash).NotNull().WithMessage("Indicá si la operación es en efectivo");
        RuleFor(x => x.IsActive).NotNull().WithMessage("Indicá si la operación está activa");
    }
}

/// <summary>Código de 3 letras (spec HU17b; se guarda en mayúsculas como los códigos ISO 4217, Estimado).</summary>
public class MonedaValidator : AbstractValidator<MonedaRequest>
{
    public MonedaValidator()
    {
        RuleFor(x => x.Code).Must(c => c is not null && c.Trim().Length == 3 && c.Trim().All(char.IsAsciiLetter))
            .WithMessage("El código de la moneda debe tener 3 letras");
        RuleFor(x => x.Name).Nombre("de la moneda", 40);
    }
}

public class CrearCuentaBancariaValidator : AbstractValidator<CrearCuentaBancariaRequest>
{
    public CrearCuentaBancariaValidator() => RuleFor(x => x.Name).Nombre("de la cuenta bancaria", 60);
}

public class EditarCuentaBancariaValidator : AbstractValidator<EditarCuentaBancariaRequest>
{
    public EditarCuentaBancariaValidator()
    {
        RuleFor(x => x.Name).Nombre("de la cuenta bancaria", 60);
        RuleFor(x => x.IsActive).NotNull().WithMessage("Indicá si la cuenta bancaria está activa");
    }
}
