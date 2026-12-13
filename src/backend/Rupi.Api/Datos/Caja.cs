namespace Rupi.Api.Datos;

/// <summary>Movimiento de caja (tabla cash_movements). Nunca se borra: anular lo marca (is_voided) y conserva el importe.
/// is_income sale del grupo de la operación y channel de cash_operations.is_cash; se guardan al registrar (decisión del 13/12).
/// El concepto se guarda en observations.</summary>
public class MovimientoCaja
{
    public int Id { get; set; }
    public int BusinessUnitId { get; set; }
    public int CashOperationId { get; set; }
    public int CurrencyId { get; set; }
    public DateOnly MovementDate { get; set; }
    public bool IsIncome { get; set; }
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
