using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>HU07b1: registrar la cobranza de un residente. Una sola transacción: el ingreso en caja, el asiento «pago» de su cuenta corriente y la fila del historial.
/// No toca el estado de las cuotas (HU07b2 reparte la cobranza). Un residente dado de baja también puede pagar deuda vieja.</summary>
public class CobranzaService(RupiDbContext db)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
    private static Resultado Invalido(string campo, string mensaje) => new(400, new { mensaje, errores = new[] { new { campo, mensaje } } });
    private static string Pesos(decimal v) => "$ " + v.ToString("#,##0.00", new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });

    public async Task<Resultado> Registrar(int actorId, int residenteId, CobranzaRequest p)
    {
        var residente = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == residenteId);
        if (residente is null) return new Resultado(404, new { mensaje = "El residente no existe" });

        if (!await db.Unidades.AnyAsync(u => u.Id == p.BusinessUnitId && u.IsActive))
            return Invalido("businessUnitId", "La unidad de gestión no existe o está inactiva");
        var op = await db.OperacionesCaja.AsNoTracking().FirstOrDefaultAsync(o => o.Id == p.CashOperationId && o.IsActive);
        var grupo = op is null ? null : await db.GruposOperacionCaja.AsNoTracking().FirstOrDefaultAsync(g => g.Id == op.CashOperationGroupId && g.IsActive);
        if (op is null || grupo is null) return Invalido("cashOperationId", "La operación no existe o está inactiva");
        if (!grupo.IsIncome) return Invalido("cashOperationId", "La cobranza necesita una operación de ingreso");
        if (!await db.Monedas.AnyAsync(m => m.Id == p.CurrencyId)) return Invalido("currencyId", "La moneda no existe");

        var canal = op.IsCash ? "efectivo" : "banco";
        if (canal == "banco")
        {
            if (p.BankAccountId is null || !await db.CuentasBancarias.AnyAsync(c => c.Id == p.BankAccountId && c.IsActive))
                return Invalido("bankAccountId", "Elegí una cuenta bancaria activa para el cobro bancario");
        }
        else if (string.IsNullOrWhiteSpace(p.ReceiptNumber))
            return Invalido("receiptNumber", "Falta el nº de planilla (solo el cobro bancario puede ir sin planilla)");

        var fecha = p.MovementDate!.Value;
        var importe = p.Amount!.Value;
        var concepto = $"Cobranza cuota {p.Period!.Value.Month:00}/{p.Period.Value.Year}";
        await using var tx = await db.Database.BeginTransactionAsync();
        var m = new MovimientoCaja
        {
            BusinessUnitId = p.BusinessUnitId!.Value, CashOperationId = op.Id, CurrencyId = p.CurrencyId!.Value, MovementDate = fecha, Channel = canal,
            BankAccountId = canal == "banco" ? p.BankAccountId : null, Amount = importe,
            ReceiptNumber = string.IsNullOrWhiteSpace(p.ReceiptNumber) ? null : p.ReceiptNumber.Trim(), IsVoided = false,
            Observations = string.IsNullOrWhiteSpace(p.Observations) ? concepto : $"{concepto}. {p.Observations.Trim()}"
        };
        db.MovimientosCaja.Add(m);
        await db.SaveChangesAsync();
        var asiento = new AsientoCuentaResidente
        {
            ResidentId = residenteId, CashMovementId = m.Id, EntryDate = fecha, Concept = concepto, EntryType = "pago", Amount = importe
        };
        db.AsientosCuentaResidente.Add(asiento);
        await db.SaveChangesAsync();
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "cash_movements", RecordId = m.Id, BusinessUnitId = m.BusinessUnitId,
            Detail = JsonSerializer.Serialize(new { cobranza = true, importe, canal, residenteId, asientoId = asiento.Id, periodo = concepto })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(201, new { id = m.Id, asientoId = asiento.Id, mensaje = $"Se registró la cobranza de {Pesos(importe)} de {residente.FirstName} {residente.LastName}" });
    }
}
