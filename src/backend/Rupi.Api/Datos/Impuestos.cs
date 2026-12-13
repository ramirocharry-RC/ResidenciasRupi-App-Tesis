namespace Rupi.Api.Datos;

/// <summary>Impuesto o servicio (tabla tax_services), con su unidad de gestión por defecto. Se inactiva, no se borra.</summary>
public class ImpuestoServicio
{
    public int Id { get; set; }
    public int BusinessUnitId { get; set; }
    public string Name { get; set; } = "";
    public string ServiceType { get; set; } = "";
    public bool IsActive { get; set; }
}

/// <summary>Carga de un período de un impuesto o servicio (tabla tax_service_charges).
/// Pendiente ("Para pagar") mientras paid_date sea nulo; el pago (HU09c) completa cash_movement_id, paid_amount y paid_date.</summary>
public class CargoImpuesto
{
    public int Id { get; set; }
    public int TaxServiceId { get; set; }
    public int? CashMovementId { get; set; }
    public DateOnly Period { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal? PaidAmount { get; set; }
    public DateOnly? PaidDate { get; set; }
}
