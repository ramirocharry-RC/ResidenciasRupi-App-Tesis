namespace Rupi.Api.Datos;

/// <summary>Residente con su ficha y el valor de la cuota (tabla residents). Nunca se borra: se da de baja pasando a inactivo (RNF03).</summary>
public class Residente
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? DocumentNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public decimal MonthlyFeeAmount { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>Observación del residente (tabla resident_notes). Con is_debt_detail e importe, es un detalle de deuda para el cuadro de deuda (HU03).</summary>
public class NotaResidente
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public DateOnly NoteDate { get; set; }
    public string Text { get; set; } = "";
    public bool IsDebtDetail { get; set; }
    public decimal? Amount { get; set; }
}
