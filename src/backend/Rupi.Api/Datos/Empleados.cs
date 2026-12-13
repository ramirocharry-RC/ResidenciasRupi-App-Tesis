namespace Rupi.Api.Datos;

/// <summary>Ficha de empleado (tabla employees, HU16). Se inactiva, no se borra.</summary>
public class Empleado
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? DocumentNumber { get; set; }
    public string? Phone { get; set; }
    public string? Position { get; set; }
    public bool IsActive { get; set; }
}
