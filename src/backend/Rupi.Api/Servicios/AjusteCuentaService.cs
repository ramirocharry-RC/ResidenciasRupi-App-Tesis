using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>HU15 (CU20): descuentos e intereses cargados a mano en la cuenta corriente. Un interés es un asiento «cargo» y un descuento un asiento «pago», los dos SIN cuota
/// (ADR-012: el cargo de una cuota se deriva de monthly_fees y nunca se asienta). No hay cálculo automático. Un descuento no puede dejar saldo a favor: no supera lo que
/// debe el residente. Quién y cuándo queda en el historial (audit_log). También se puede ajustar la cuenta de un residente dado de baja.</summary>
public class AjusteCuentaService(RupiDbContext db, CuentaCorrienteService cuenta)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
    private static string Pesos(decimal v) => "$ " + v.ToString("#,##0.00", new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });

    public async Task<Resultado> Registrar(int actorId, int residenteId, AjusteCuentaRequest p)
    {
        var residente = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == residenteId);
        if (residente is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var esDescuento = p.Kind == "descuento";
        var importe = p.Amount!.Value;
        await using var tx = await db.Database.BeginTransactionAsync();
        // Se bloquea al residente: dos descuentos a la vez no pueden pasar juntos la deuda.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM residents WHERE id = {residenteId} FOR UPDATE");
        if (esDescuento)
        {
            var saldo = await cuenta.Saldo(residenteId);
            if (importe > Math.Max(saldo, 0m))
            {
                var m = $"El descuento no puede superar lo que debe el residente ({Pesos(Math.Max(saldo, 0m))})";
                return new Resultado(400, new { mensaje = m, errores = new[] { new { campo = "amount", mensaje = m } } });
            }
        }
        var asiento = new AsientoCuentaResidente
        {
            ResidentId = residenteId, EntryDate = p.Date ?? ReservaService.Hoy(), Concept = p.Concept!.Trim(), EntryType = esDescuento ? "pago" : "cargo", Amount = importe
        };
        db.AsientosCuentaResidente.Add(asiento);
        await db.SaveChangesAsync();
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "resident_account_entries", RecordId = asiento.Id,
            Detail = JsonSerializer.Serialize(new { ajuste = p.Kind, importe, residenteId, concepto = asiento.Concept, fecha = asiento.EntryDate })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var texto = esDescuento ? "el descuento" : "el interés";
        return new Resultado(201, new { id = asiento.Id, mensaje = $"Se registró {texto} de {Pesos(importe)} en la cuenta de {residente.FirstName} {residente.LastName}" });
    }
}
