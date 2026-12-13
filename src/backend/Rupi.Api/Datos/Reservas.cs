namespace Rupi.Api.Datos;

/// <summary>
/// Reserva de una cama para un año (tabla bed_reservations). reservation_date es el día en que se registró la reserva.
/// No hay estado guardado: "cama reservada" y "residente con reserva" se deducen de esta tabla.
/// </summary>
public class ReservaDeCama
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public int BedId { get; set; }
    public short ReservationYear { get; set; }
    public DateOnly ReservationDate { get; set; }
}

