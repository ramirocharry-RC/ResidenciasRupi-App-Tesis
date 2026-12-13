using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>Pedido de reserva. La seña (importe escrito a mano, mayor que 0) todavía no tiene dónde guardarse: ver ReservaService.</summary>
public record CrearReservaRequest(int? ResidentId, int? BedId, int? ReservationYear, decimal? Sena);

/// <summary>
/// Reglas de entrada de la reserva (FluentValidation; también se validan en el formulario de Angular).
/// Año: el año en curso o el siguiente (spec HU06a2, decisión RESUELTA; el tope exacto es Estimado). Un año anterior
/// al actual es una "fecha pasada" (HU06a2 CA2). Seña: mayor que 0 y como numeric(12,2) (Deducido, ingeniero jefe 13/12).
/// </summary>
public class CrearReservaValidator : AbstractValidator<CrearReservaRequest>
{
    public CrearReservaValidator()
    {
        RuleFor(x => x.ResidentId).NotNull().WithMessage("El residente es obligatorio");
        RuleFor(x => x.BedId).NotNull().WithMessage("La cama es obligatoria");
        RuleFor(x => x.ReservationYear).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("El año de la reserva es obligatorio")
            .Must(a => a >= ReservaService.Hoy().Year).WithMessage("No se puede reservar para un año pasado")
            .Must(a => a <= ReservaService.Hoy().Year + 1).WithMessage("Solo se puede reservar para el año en curso o el siguiente");
        When(x => x.Sena is not null, () =>
            RuleFor(x => x.Sena).Cascade(CascadeMode.Stop)
                .GreaterThan(0).WithMessage("La seña debe ser mayor que 0")
                .PrecisionScale(12, 2, true).WithMessage("La seña admite hasta 10 enteros y 2 decimales"));
    }
}
