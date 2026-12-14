using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>Pedido de reserva. La reserva no lleva plata: la seña es un ingreso de caja (HU04) con el concepto "Seña", vinculado al residente en su cuenta corriente (decisión de Ramiro 13/12).</summary>
public record CrearReservaRequest(int? ResidentId, int? BedId, int? ReservationYear);

/// <summary>
/// Reglas de entrada de la reserva (FluentValidation; también se validan en el formulario de Angular).
/// Año: el año en curso o el siguiente (spec HU06a2, decisión RESUELTA; el tope exacto es Estimado). Un año anterior
/// al actual es una "fecha pasada" (HU06a2 CA2).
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
    }
}
