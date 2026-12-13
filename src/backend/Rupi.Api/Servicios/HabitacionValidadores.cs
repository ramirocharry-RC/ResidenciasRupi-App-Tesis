using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>Características de una habitación que se cargan al crearla y al modificarla.</summary>
public interface IDatosHabitacion
{
    string? Number { get; }
    string? RoomType { get; }
    string? Gender { get; }
    int? BedCount { get; }
}

public record CrearHabitacionRequest(int? BusinessUnitId, string? Number, string? RoomType, string? Gender, int? BedCount) : IDatosHabitacion;
public record ModificarHabitacionRequest(string? Number, string? RoomType, string? Gender, int? BedCount) : IDatosHabitacion;

/// <summary>
/// Reglas de entrada de la habitación (FluentValidation; también se validan en el formulario de Angular).
/// Largos: los de src/db/schema.sql (rooms). Cantidad de camas de 1 a 20: Estimado (la spec HU14a no la fija).
/// </summary>
public class DatosHabitacionValidator : AbstractValidator<IDatosHabitacion>
{
    public const int CamasMaximo = 20;

    public DatosHabitacionValidator()
    {
        RuleFor(x => x.Number).NotEmpty().WithMessage("El número de habitación es obligatorio")
            .MaximumLength(10).WithMessage("El número de habitación admite hasta 10 caracteres")
            .Must(SinControl).WithMessage("El número de habitación tiene caracteres no permitidos");
        RuleFor(x => x.RoomType).NotEmpty().WithMessage("El tipo de habitación es obligatorio")
            .MaximumLength(30).WithMessage("El tipo de habitación admite hasta 30 caracteres")
            .Must(SinControl).WithMessage("El tipo de habitación tiene caracteres no permitidos");
        RuleFor(x => x.Gender).MaximumLength(15).WithMessage("El género admite hasta 15 caracteres")
            .Must(SinControl).WithMessage("El género tiene caracteres no permitidos");
        RuleFor(x => x.BedCount).NotNull().WithMessage("La cantidad de camas es obligatoria")
            .InclusiveBetween(1, CamasMaximo).WithMessage($"La cantidad de camas va de 1 a {CamasMaximo}");
    }

    private static bool SinControl(string? s) => s is null || !s.Any(char.IsControl);
}

public class CrearHabitacionValidator : AbstractValidator<CrearHabitacionRequest>
{
    public CrearHabitacionValidator()
    {
        RuleFor(x => x.BusinessUnitId).NotNull().WithMessage("La residencia es obligatoria");
        Include(new DatosHabitacionValidator());
    }
}

public class ModificarHabitacionValidator : AbstractValidator<ModificarHabitacionRequest>
{
    public ModificarHabitacionValidator() => Include(new DatosHabitacionValidator());
}
