namespace Rupi.Api.Datos;

/// <summary>Cuota o cargo mensual de un residente (tabla monthly_fees). period es el primer día del mes. Se paga o se corrige, no se borra.</summary>
public class CuotaMensual
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public DateOnly Period { get; set; }
    public DateOnly DueDate { get; set; }
    public string Concept { get; set; } = "";
    public string ConceptType { get; set; } = "cuota";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "pendiente";
}
