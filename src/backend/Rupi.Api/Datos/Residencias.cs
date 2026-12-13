namespace Rupi.Api.Datos;

/// <summary>Residencia o kiosco (tabla business_units). Se inactiva, no se borra (RNF03).</summary>
public class UnidadDeNegocio
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string UnitType { get; set; } = "";
    public bool IsActive { get; set; }
}
