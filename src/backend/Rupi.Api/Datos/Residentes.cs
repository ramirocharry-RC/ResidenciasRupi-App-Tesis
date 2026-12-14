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
