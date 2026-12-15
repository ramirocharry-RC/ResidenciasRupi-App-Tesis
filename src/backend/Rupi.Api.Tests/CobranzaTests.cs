using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07b1 (registrar cobranza): una cobranza es un ingreso de caja más el asiento «pago» del residente, en una sola transacción.
/// Módulo cuotas (la spec lo llama «cuentas»), permiso modificar. No toca el estado de las cuotas (eso es HU07b2). Datos inventados.</summary>
public class CobranzaTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _cobroEfectivo, _cobroBanco, _egreso, _moneda, _banco, _residente;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public CobranzaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo cobranza','residencia',true) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        var egresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos demo',false,true,false) RETURNING id");
        _cobroEfectivo = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro en efectivo',true,true) RETURNING id");
        _cobroBanco = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro por transferencia',true,false) RETURNING id");
        _egreso = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({egresos},'Pago de servicio',true,true) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _banco = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta Banco A',true) RETURNING id");
        _residente = Residente();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string Ruta(int residente) => $"/api/residents/{residente}/collections";

    private int Residente(bool activo = true) => RupiFactory.Escalar<int>(
        $"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Cobranza',300,{(activo ? "true" : "false")}) RETURNING id");

    private Dictionary<string, object?> Efectivo(decimal importe = 200.00m, string? planilla = "15") => new()
    {
        ["businessUnitId"] = _unidad, ["cashOperationId"] = _cobroEfectivo, ["currencyId"] = _moneda, ["movementDate"] = "2026-12-10",
        ["period"] = "2026-12-01", ["amount"] = importe, ["receiptNumber"] = planilla
    };

    private Dictionary<string, object?> Transferencia(string? planilla = null) => new()
    {
        ["businessUnitId"] = _unidad, ["cashOperationId"] = _cobroBanco, ["currencyId"] = _moneda, ["movementDate"] = "2026-12-10",
        ["period"] = "2026-12-01", ["amount"] = 200.00m, ["bankAccountId"] = _banco, ["receiptNumber"] = planilla
    };

    private static Dictionary<string, object?> Sin(Dictionary<string, object?> pedido, string campo) { pedido.Remove(campo); return pedido; }
    private static Dictionary<string, object?> Con(Dictionary<string, object?> pedido, string campo, object? valor) { pedido[campo] = valor; return pedido; }

    private static int Movimientos() => RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements");
    private static int Asientos() => RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries");
    private static async Task<int> Id(HttpResponseMessage r) => (await Json(r)).GetProperty("id").GetInt32();

    // CA1 [normal] T-HU07b1-1: la cobranza con unidad, período, concepto, moneda e importe ingresa a caja y acredita al residente.
    [Fact]
    public async Task HU07b1_Registra_CobranzaUnidadGestionPeriodo_IngresaCaja()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Efectivo());
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await Json(r);
        var id = j.GetProperty("id").GetInt32();
        Assert.Contains("200,00", j.GetProperty("mensaje").GetString());
        Assert.Equal(_unidad, RupiFactory.Escalar<int>($"SELECT business_unit_id FROM cash_movements WHERE id={id}"));
        Assert.Equal(_cobroEfectivo, RupiFactory.Escalar<int>($"SELECT cash_operation_id FROM cash_movements WHERE id={id}"));
        Assert.Equal(_moneda, RupiFactory.Escalar<int>($"SELECT currency_id FROM cash_movements WHERE id={id}"));
        Assert.Equal(200.00m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={id}"));
        Assert.Equal("efectivo", RupiFactory.Escalar<string>($"SELECT channel FROM cash_movements WHERE id={id}"));
        Assert.Equal("15", RupiFactory.Escalar<string>($"SELECT receipt_number FROM cash_movements WHERE id={id}"));
        Assert.False(RupiFactory.Escalar<bool>($"SELECT is_voided FROM cash_movements WHERE id={id}"));
        // El asiento: un «pago» positivo del residente, atado al movimiento, con el período en el concepto.
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM resident_account_entries WHERE cash_movement_id={id} AND resident_id={_residente} AND entry_type='pago' AND amount=200.00"));
        Assert.Equal("Cobranza cuota 12/2026", RupiFactory.Escalar<string>($"SELECT concept FROM resident_account_entries WHERE cash_movement_id={id}"));
        // Y el movimiento se ve en caja como un ingreso.
        var comprobante = await admin.GetFromJsonAsync<JsonElement>($"/api/cash-movements/{id}/receipt");
        Assert.True(comprobante.GetProperty("esIngreso").GetBoolean());
    }

    [Fact]
    public async Task HU07b1_Registra_PeriodoDeUnDigito_ConceptoConCeroAdelante()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "period", "2027-03-15"));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal("Cobranza cuota 03/2027", RupiFactory.Escalar<string>($"SELECT concept FROM resident_account_entries WHERE cash_movement_id={await Id(r)}"));
    }

    // CA2 [error] T-HU07b1-2: importe cero o negativo se rechaza, sin dejar nada a medias.
    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("-0.01")]
    [InlineData("10.555")]
    [InlineData("10000000000")]
    public async Task HU07b1_Registra_ImporteCeroNegativoOInvalido_Rechaza(string importe)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "amount", decimal.Parse(importe, Inv)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("amount", (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(0, Movimientos());
        Assert.Equal(0, Asientos());
    }

    [Fact]
    public async Task HU07b1_Registra_ImporteComoTexto_400()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "amount", "doscientos"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(0, Movimientos());
    }

    // CA3 [borde] T-HU07b1-3: la transferencia sin planilla se acepta, con cuenta bancaria.
    [Fact]
    public async Task HU07b1_Registra_TransferenciaSinNPlanilla_Acepta()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Transferencia());
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = await Id(r);
        Assert.Equal("banco", RupiFactory.Escalar<string>($"SELECT channel FROM cash_movements WHERE id={id}"));
        Assert.Equal(_banco, RupiFactory.Escalar<int>($"SELECT bank_account_id FROM cash_movements WHERE id={id}"));
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM cash_movements WHERE id={id} AND receipt_number IS NOT NULL"));
    }

    [Fact]
    public async Task HU07b1_Registra_TransferenciaSinCuentaOConCuentaInactiva_400()
    {
        var admin = await Admin();
        var sin = await admin.PostAsJsonAsync(Ruta(_residente), Sin(Transferencia(), "bankAccountId"));
        Assert.Equal(HttpStatusCode.BadRequest, sin.StatusCode);
        Assert.Equal("bankAccountId", (await Json(sin)).GetProperty("errores")[0].GetProperty("campo").GetString());
        var inactiva = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta vieja',false) RETURNING id");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Transferencia(), "bankAccountId", inactiva))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Transferencia(), "bankAccountId", 99999))).StatusCode);
        Assert.Equal(0, Movimientos());
    }

    [Fact]
    public async Task HU07b1_Registra_EfectivoSinPlanilla_400()
    {
        var admin = await Admin();
        foreach (var planilla in new string?[] { null, "", "   " })
        {
            var r = await admin.PostAsJsonAsync(Ruta(_residente), Efectivo(planilla: planilla));
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("receiptNumber", (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString());
        }
        Assert.Equal(0, Movimientos());
    }

    [Theory]
    [InlineData("businessUnitId")]
    [InlineData("cashOperationId")]
    [InlineData("currencyId")]
    [InlineData("movementDate")]
    [InlineData("period")]
    [InlineData("amount")]
    public async Task HU07b1_Registra_FaltaUnCampoObligatorio_400ConElCampo(string campo)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Sin(Efectivo(), campo));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(await Json(r) is var j ? j.GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()) : [], c => c == campo);
        Assert.Equal(0, Movimientos());
    }

    [Theory]
    [InlineData("period", "1999-12-01")]
    [InlineData("period", "2101-01-01")]
    [InlineData("period", "9999-12-31")]
    [InlineData("movementDate", "1999-12-31")]
    [InlineData("movementDate", "2100-01-01")]
    public async Task HU07b1_Registra_FechaOPeriodoFueraDeRango_400(string campo, string valor)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), campo, valor));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(campo, (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(0, Movimientos());
    }

    [Fact]
    public async Task HU07b1_Registra_FechaMasDeUnAnoAdelante_400_PeroHastaUnAnoSeAcepta()
    {
        var admin = await Admin();
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "movementDate", hoy.AddYears(1).AddDays(1).ToString("yyyy-MM-dd")))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "movementDate", hoy.AddYears(1).ToString("yyyy-MM-dd")))).StatusCode);
    }

    [Fact]
    public async Task HU07b1_Registra_OperacionDeEgresoInactivaOInexistente_400()
    {
        var admin = await Admin();
        var egreso = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "cashOperationId", _egreso));
        Assert.Equal(HttpStatusCode.BadRequest, egreso.StatusCode);
        Assert.Equal("cashOperationId", (await Json(egreso)).GetProperty("errores")[0].GetProperty("campo").GetString());
        var inactiva = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) SELECT cash_operation_group_id,'Cobro viejo',false,true FROM cash_operations WHERE id={_cobroEfectivo} RETURNING id");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "cashOperationId", inactiva))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "cashOperationId", 99999))).StatusCode);
        Assert.Equal(0, Movimientos());
    }

    [Fact]
    public async Task HU07b1_Registra_UnidadInactivaOMonedaInexistente_400()
    {
        var admin = await Admin();
        var cerrada = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia cerrada','residencia',false) RETURNING id");
        var u = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "businessUnitId", cerrada));
        Assert.Equal(HttpStatusCode.BadRequest, u.StatusCode);
        Assert.Equal("businessUnitId", (await Json(u)).GetProperty("errores")[0].GetProperty("campo").GetString());
        var m = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "currencyId", 99999));
        Assert.Equal(HttpStatusCode.BadRequest, m.StatusCode);
        Assert.Equal("currencyId", (await Json(m)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(0, Movimientos());
    }

    [Fact]
    public async Task HU07b1_Registra_PlanillaOObservacionesMuyLargas_400()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Efectivo(planilla: new string('9', 21)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "observations", new string('x', 501)))).StatusCode);
        Assert.Equal(0, Movimientos());
    }

    [Fact]
    public async Task HU07b1_Registra_ResidenteInexistente_404_YResidenteInactivo_Acepta()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync(Ruta(99999), Efectivo())).StatusCode);
        Assert.Equal(0, Movimientos());
        // Un residente dado de baja puede pagar deuda vieja.
        var baja = Residente(activo: false);
        var r = await admin.PostAsJsonAsync(Ruta(baja), Efectivo());
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM resident_account_entries WHERE resident_id={baja} AND entry_type='pago'"));
    }

    // Pago parcial y pago mayor que la deuda: HU07b1 solo registra el ingreso y el asiento; las cuotas no cambian (eso es HU07b2).
    [Theory]
    [InlineData("50.00")]
    [InlineData("5000.00")]
    public async Task HU07b1_Registra_PagoParcialOMayorQueLaDeuda_AceptaYNoTocaLasCuotas(string importe)
    {
        var admin = await Admin();
        RupiFactory.Escalar<int>($"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({_residente},'2026-12-01','2026-12-10','Cuota de prueba','cuota',300,'pendiente') RETURNING id");
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Con(Efectivo(), "amount", decimal.Parse(importe, Inv)));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal("pendiente", RupiFactory.Escalar<string>($"SELECT status FROM monthly_fees WHERE resident_id={_residente}"));
        Assert.Equal(300m, RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE resident_id={_residente}"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM payment_applications"));
    }

    // CA4 [normal] T-HU07b1-4: cartel con la acción y una fila en el historial que referencia el movimiento y el asiento.
    [Fact]
    public async Task HU07b1_Completa_AccionAgrega_MuestraCartelAccionRealizadaYHistorial()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Efectivo());
        var j = await Json(r);
        Assert.Contains("cobranza", j.GetProperty("mensaje").GetString()!.ToLowerInvariant());
        Assert.Contains("Ana Cobranza", j.GetProperty("mensaje").GetString());
        var id = j.GetProperty("id").GetInt32();
        var asiento = RupiFactory.Escalar<int>($"SELECT id FROM resident_account_entries WHERE cash_movement_id={id}");
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_movements' AND record_id={id} AND action='crear'"));
        var detalle = RupiFactory.Escalar<string>($"SELECT detail FROM audit_log WHERE table_name='cash_movements' AND record_id={id} AND action='crear'");
        Assert.Contains($"\"asientoId\":{asiento}", detalle.Replace(" ", ""));
        Assert.Contains($"\"residenteId\":{_residente}", detalle.Replace(" ", ""));
        Assert.Equal(_unidad, RupiFactory.Escalar<int>($"SELECT business_unit_id FROM audit_log WHERE table_name='cash_movements' AND record_id={id}"));
    }

    // Permisos: módulo cuotas con modificar. Ver solo, otro módulo o sin sesión no registran.
    [Fact]
    public async Task HU07b1_Registra_PermisoCuotasModificar_SiNoCaja_NoAlcanza()
    {
        var admin = await Admin();
        var modifica = await _f.CrearUsuario(admin, "cobrador", "ClaveDePrueba-2026");
        await _f.Permisos(admin, modifica, "cuotas", true, true);
        var soloVer = await _f.CrearUsuario(admin, "solo_ver_cuotas", "ClaveDePrueba-2026");
        await _f.Permisos(admin, soloVer, "cuotas", true, false);
        var deCaja = await _f.CrearUsuario(admin, "solo_caja", "ClaveDePrueba-2026");
        await _f.Permisos(admin, deCaja, "caja", true, true);

        Assert.Equal(HttpStatusCode.Forbidden, (await (await _f.ClienteConSesion("solo_ver_cuotas", "ClaveDePrueba-2026")).PostAsJsonAsync(Ruta(_residente), Efectivo())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await _f.ClienteConSesion("solo_caja", "ClaveDePrueba-2026")).PostAsJsonAsync(Ruta(_residente), Efectivo())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PostAsJsonAsync(Ruta(_residente), Efectivo())).StatusCode);
        Assert.Equal(0, Movimientos());
        // Con cuotas/modificar alcanza, sin necesitar además permiso de caja.
        Assert.Equal(HttpStatusCode.Created, (await (await _f.ClienteConSesion("cobrador", "ClaveDePrueba-2026")).PostAsJsonAsync(Ruta(_residente), Efectivo())).StatusCode);
        Assert.Equal(1, Movimientos());
    }

    // La base rechaza un asiento con importe cero o negativo (ck_entry_amount_pos).
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void HU07b1_BaseDeDatos_AsientoConImporteCeroONegativo_Rechaza(string importe)
    {
        Assert.ThrowsAny<Exception>(() => RupiFactory.Escalar<int>(
            $"INSERT INTO resident_account_entries(resident_id,entry_date,concept,entry_type,amount) VALUES ({_residente},'2026-12-10','Prueba','pago',{importe}) RETURNING id"));
    }

    // Una sola transacción: si el asiento no se puede guardar, tampoco queda el movimiento de caja.
    [Fact]
    public async Task HU07b1_Registra_FallaElAsiento_NoQuedaElMovimiento()
    {
        var admin = await Admin();
        // Un disparador de prueba hace fallar el INSERT del asiento (solo existe en esta base de pruebas).
        RupiFactory.Escalar<int>("CREATE FUNCTION falla_asiento() RETURNS trigger AS $$ BEGIN RAISE EXCEPTION 'falla de prueba'; END $$ LANGUAGE plpgsql; SELECT 1");
        RupiFactory.Escalar<int>("CREATE TRIGGER t_falla_asiento BEFORE INSERT ON resident_account_entries FOR EACH ROW EXECUTE FUNCTION falla_asiento(); SELECT 1");
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Efectivo());
        Assert.True((int)r.StatusCode >= 500);
        Assert.Equal(0, Movimientos());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE action='crear' AND table_name='cash_movements'"));
    }

    // El movimiento se puede ver y anular desde caja como cualquier otro; la anulación revierte el pago con un cargo.
    [Fact]
    public async Task HU07b1_AnulaDesdeCaja_RevierteElPagoDelResidente()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync(Ruta(_residente), Efectivo()));
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{id}/void", null)).StatusCode);
        Assert.True(RupiFactory.Escalar<bool>($"SELECT is_voided FROM cash_movements WHERE id={id}"));
        Assert.Equal(0m, RupiFactory.Escalar<decimal>(
            $"SELECT coalesce(sum(CASE entry_type WHEN 'pago' THEN amount ELSE -amount END),0) FROM resident_account_entries WHERE resident_id={_residente}"));
        // El cargo de reversión nombra la cobranza, no una seña.
        Assert.Equal("Anulación cobranza cuota 12/2026", RupiFactory.Escalar<string>(
            $"SELECT concept FROM resident_account_entries WHERE cash_movement_id={id} AND entry_type='cargo'"));
    }

    // Editar la cobranza desde caja cambia el importe en el movimiento y en el asiento, sin pisar el concepto con el de una seña.
    [Fact]
    public async Task HU07b1_EditaDesdeCaja_ActualizaElAsientoYConservaElConcepto()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync(Ruta(_residente), Efectivo()));
        var editar = await admin.PutAsJsonAsync($"/api/cash-movements/{id}", new
        {
            businessUnitId = _unidad, cashOperationId = _cobroEfectivo, currencyId = _moneda, movementDate = "2026-12-11",
            amount = 250.00m, receiptNumber = "16", observations = "Corrección de prueba"
        });
        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Equal(250.00m, RupiFactory.Escalar<decimal>($"SELECT amount FROM resident_account_entries WHERE cash_movement_id={id}"));
        Assert.Equal("Cobranza cuota 12/2026", RupiFactory.Escalar<string>($"SELECT concept FROM resident_account_entries WHERE cash_movement_id={id}"));
    }

    [Fact]
    public async Task HU07b1_EditaDesdeCaja_NoPuedeConvertirseEnEgreso_400()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync(Ruta(_residente), Efectivo()));
        var r = await admin.PutAsJsonAsync($"/api/cash-movements/{id}", new
        {
            businessUnitId = _unidad, cashOperationId = _egreso, currencyId = _moneda, movementDate = "2026-12-10",
            amount = 200.00m, receiptNumber = "15", observations = "Intento de cambiar a egreso"
        });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(_cobroEfectivo, RupiFactory.Escalar<int>($"SELECT cash_operation_id FROM cash_movements WHERE id={id}"));
    }
}
