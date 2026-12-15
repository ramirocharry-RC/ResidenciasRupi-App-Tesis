namespace Rupi.Api.Datos;

/// <summary>Movimiento de caja (tabla cash_movements). Nunca se borra: anular lo marca (is_voided) y conserva el importe.
/// Ingreso o egreso se deriva por join del grupo de la operación (cash_operation_groups.is_income): no se copia acá (3FN).
/// channel figura en el diccionario de datos y se guarda (efectivo o banco, según cash_operations.is_cash al registrar).
/// El concepto se guarda en observations.</summary>
public class MovimientoCaja
{
    public int Id { get; set; }
    public int BusinessUnitId { get; set; }
    public int CashOperationId { get; set; }
    public int CurrencyId { get; set; }
    public DateOnly MovementDate { get; set; }
    public string Channel { get; set; } = "efectivo";
    public int? BankAccountId { get; set; }
    public decimal Amount { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? PaidTo { get; set; }
    public bool IsVoided { get; set; }
    public DateTime? VoidedAt { get; set; }
    public int? VoidedBy { get; set; }
    public string? Observations { get; set; }
}

/// <summary>Asiento de la cuenta corriente de un residente (tabla resident_account_entries). La seña entra como un pago sin cuota.</summary>
public class AsientoCuentaResidente
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public int? MonthlyFeeId { get; set; }
    public int? CashMovementId { get; set; }
    public DateOnly EntryDate { get; set; }
    public string Concept { get; set; } = "";
    public string EntryType { get; set; } = "";
    public decimal Amount { get; set; }
}

/// <summary>Aplicación de una cobranza a una cuota (tabla payment_applications): cuánto de ese movimiento de caja se imputó a esa cuota.
/// Una cobranza y una cuota se aplican una sola vez entre sí (único cash_movement_id + monthly_fee_id); nada se borra.</summary>
public class AplicacionPago
{
    public int Id { get; set; }
    public int CashMovementId { get; set; }
    public int MonthlyFeeId { get; set; }
    public decimal AppliedAmount { get; set; }
}
