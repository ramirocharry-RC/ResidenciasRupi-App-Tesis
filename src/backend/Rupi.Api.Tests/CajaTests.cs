using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU04 (caja): un test por criterio de aceptación (AC1 a AC10) más la seña (decisión del 13/12). Datos inventados.</summary>
public class CajaTests : IDisposable
{
    private readonly RupiFactory _f;
    private int _unidad, _cobro, _pagoServicio, _sena, _moneda, _banco;

    public CajaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo caja','residencia',true) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        var egresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos demo',false,true,false) RETURNING id");
        _cobro = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro de cuota',true,true) RETURNING id");
        _sena = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Seña',true,true) RETURNING id");
        _pagoServicio = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({egresos},'Pago de servicio',true,false) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _banco = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta demo',true) RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private object Efectivo(object? importe = null, string? planilla = "1234", string? concepto = "Cobro de cuota de prueba") => new
    {
        businessUnitId = _unidad, cashOperationId = _cobro, currencyId = _moneda, movementDate = "2026-12-10",
        amount = importe ?? 1000.00m, receiptNumber = planilla, observations = concepto
    };

    private object Banco(string? planilla = null) => new
    {
        businessUnitId = _unidad, cashOperationId = _pagoServicio, currencyId = _moneda, movementDate = "2026-12-10",
        amount = 500.50m, bankAccountId = _banco, receiptNumber = planilla, paidTo = "Proveedor demo", observations = "Pago de luz de prueba"
    };

    private static async Task<int> Id(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

    private async Task<HttpClient> ConSoloVer()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "solo_ver_caja", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "caja", true, false);
        return await _f.ClienteConSesion("solo_ver_caja", "ClaveDePrueba-2026");
    }

    // AC1
    [Fact]
    public async Task RegistrarMovimiento_DatosValidos_QuedaRegistrado()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/cash-movements", Efectivo());
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = await Id(r);
        Assert.Equal(1000.00m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={id}"));
        // El tipo (ingreso o egreso) se deriva del grupo de la operación por join (3FN): no hay columna is_income.
        Assert.True((await admin.GetFromJsonAsync<JsonElement>($"/api/cash-movements/{id}/receipt")).GetProperty("esIngreso").GetBoolean());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM information_schema.columns WHERE table_name='cash_movements' AND column_name='is_income'"));
        Assert.Equal("efectivo", RupiFactory.Escalar<string>($"SELECT channel FROM cash_movements WHERE id={id}"));
        Assert.Equal("Cobro de cuota de prueba", RupiFactory.Escalar<string>($"SELECT observations FROM cash_movements WHERE id={id}"));
        Assert.False(RupiFactory.Escalar<bool>($"SELECT is_voided FROM cash_movements WHERE id={id}"));
    }

    // AC2
    [Fact]
    public async Task RegistrarMovimiento_EfectivoSinPlanilla_SeRechaza()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/cash-movements", Efectivo(planilla: null));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("planilla", j.GetProperty("mensaje").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("receiptNumber", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements"));
    }

    // AC3
    [Fact]
    public async Task RegistrarMovimiento_BancarioSinPlanilla_SeAcepta()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/cash-movements", Banco());
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = await Id(r);
        Assert.Equal("banco", RupiFactory.Escalar<string>($"SELECT channel FROM cash_movements WHERE id={id}"));
        Assert.False((await admin.GetFromJsonAsync<JsonElement>($"/api/cash-movements/{id}/receipt")).GetProperty("esIngreso").GetBoolean());
    }

    [Fact]
    public async Task RegistrarMovimiento_BancarioSinCuenta_SeRechazaSenalandoElCampo()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/cash-movements", new
        { businessUnitId = _unidad, cashOperationId = _pagoServicio, currencyId = _moneda, movementDate = "2026-12-10", amount = 10m, observations = "x" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("bankAccountId", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores")[0].GetProperty("campo").GetString());
    }

    // AC4
    [Theory]
    [InlineData("businessUnitId")]
    [InlineData("cashOperationId")]
    [InlineData("currencyId")]
    [InlineData("movementDate")]
    [InlineData("amount")]
    [InlineData("observations")]
    public async Task RegistrarMovimiento_SinCampoObligatorio_SeRechazaSenalandoCampo(string campo)
    {
        var admin = await Admin();
        var cuerpo = JsonSerializer.SerializeToElement(Efectivo()).EnumerateObject()
            .Where(p => p.Name != campo).ToDictionary(p => p.Name, p => p.Value);
        var r = await admin.PostAsJsonAsync("/api/cash-movements", cuerpo);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var errores = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores");
        Assert.Contains(errores.EnumerateArray(), e => e.GetProperty("campo").GetString() == campo);
    }

    // AC5
    [Fact]
    public async Task EditarMovimiento_CorrigeDato_QuedaCorregidoYConAuditoria()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Efectivo()));
        var cambio = await admin.PutAsJsonAsync($"/api/cash-movements/{id}", Efectivo(importe: 1250.75m, concepto: "Corregido"));
        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);
        Assert.Equal(1250.75m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={id}"));
        Assert.Equal("Corregido", RupiFactory.Escalar<string>($"SELECT observations FROM cash_movements WHERE id={id}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM cash_movements"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_movements' AND record_id={id} AND action='modificar'"));
    }

    // AC6
    [Fact]
    public async Task AnularMovimiento_ConservaImporteMarcaAnuladoConRegistroYNoBorra()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Efectivo()));
        var r = await admin.PostAsync($"/api/cash-movements/{id}/void", null);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True(RupiFactory.Escalar<bool>($"SELECT is_voided FROM cash_movements WHERE id={id}"));
        Assert.Equal(1000.00m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={id}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM cash_movements WHERE id={id} AND voided_at IS NOT NULL AND voided_by IS NOT NULL"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_movements' AND record_id={id} AND action='anular'"));
        // Anulado se muestra como tal y suma 0 en el comprobante.
        var c = await admin.GetFromJsonAsync<JsonElement>($"/api/cash-movements/{id}/receipt");
        Assert.True(c.GetProperty("anulado").GetBoolean());
        Assert.Equal(0m, c.GetProperty("importeQueSuma").GetDecimal());
    }

    // AC7
    [Fact]
    public async Task EditarOAnularMovimientoAnulado_SeRechaza()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Efectivo()));
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{id}/void", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/cash-movements/{id}", Efectivo(importe: 5m))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/cash-movements/{id}/void", null)).StatusCode);
        Assert.Equal(1000.00m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={id}"));
    }

    // AC8
    [Fact]
    public async Task Caja_Registrar_ConSoloPermisoVer_Devuelve403()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Efectivo()));
        var ver = await ConSoloVer();
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsJsonAsync("/api/cash-movements", Efectivo())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PutAsJsonAsync($"/api/cash-movements/{id}", Efectivo(importe: 5m))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsync($"/api/cash-movements/{id}/void", null)).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements"));
    }

    // AC9
    [Fact]
    public async Task ImprimirComprobante_MovimientoRegistrado_GeneraComprobante()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Banco()));
        var ver = await ConSoloVer();
        var r = await ver.GetAsync($"/api/cash-movements/{id}/receipt");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var c = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, c.GetProperty("id").GetInt32());
        Assert.Equal("Residencia demo caja", c.GetProperty("unidad").GetString());
        Assert.Equal("Pago de servicio", c.GetProperty("operacion").GetString());
        Assert.Equal("Egresos demo", c.GetProperty("grupo").GetString());
        Assert.Equal("ARS", c.GetProperty("moneda").GetString());
        Assert.Equal(500.50m, c.GetProperty("importe").GetDecimal());
        Assert.Equal("Proveedor demo", c.GetProperty("pagarA").GetString());
        Assert.Equal("Pago de luz de prueba", c.GetProperty("concepto").GetString());
        Assert.False(c.GetProperty("esIngreso").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await ver.GetAsync("/api/cash-movements/999999/receipt")).StatusCode);
    }

    // AC10
    [Theory]
    [InlineData("0")]
    [InlineData("-5.00")]
    [InlineData("10.123")]
    [InlineData("10000000000.00")]
    public async Task RegistrarMovimiento_ImporteCeroNegativoOFueraDeFormato_SeRechaza(string importe)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/cash-movements", Efectivo(decimal.Parse(importe, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("amount", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements"));
    }

    [Fact]
    public async Task RegistrarMovimiento_OperacionOUnidadInactiva_SeRechaza()
    {
        var admin = await Admin();
        RupiFactory.Escalar<int>($"UPDATE cash_operations SET is_active=false WHERE id={_cobro} RETURNING id");
        var r = await admin.PostAsJsonAsync("/api/cash-movements", Efectivo());
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("cashOperationId", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores")[0].GetProperty("campo").GetString());
    }

    // Decisión del 13/12: seña = ingreso de caja que además queda en la cuenta corriente del residente.
    [Fact]
    public async Task Sena_PideResidenteYLoAcreditaEnSuCuentaEnLaMismaTransaccion()
    {
        var admin = await Admin();
        var residente = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Sena','Demo',1000,true) RETURNING id");
        object Sena(int? res) => new
        { businessUnitId = _unidad, cashOperationId = _sena, currencyId = _moneda, movementDate = "2026-12-10", amount = 300m,
          receiptNumber = "77", observations = "Seña de prueba", residentId = res };

        var sin = await admin.PostAsJsonAsync("/api/cash-movements", Sena(null));
        Assert.Equal(HttpStatusCode.BadRequest, sin.StatusCode);
        Assert.Equal("residentId", (await sin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements"));

        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Sena(residente)));
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM resident_account_entries WHERE resident_id={residente} AND cash_movement_id={id} AND monthly_fee_id IS NULL AND entry_type='pago' AND amount=300 AND concept='Seña reserva 2026'"));
    }

    // Anular una seña deja el cargo de reversión con el concepto de la seña (no cambia).
    [Fact]
    public async Task Sena_AnuladaDesdeCaja_ElCargoDeReversionConservaElConceptoDeSena()
    {
        var admin = await Admin();
        var residente = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Sena','Anulada',1000,true) RETURNING id");
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", new
        { businessUnitId = _unidad, cashOperationId = _sena, currencyId = _moneda, movementDate = "2026-12-10", amount = 300m,
          receiptNumber = "78", observations = "Seña de prueba", residentId = residente }));
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{id}/void", null)).StatusCode);
        Assert.Equal("Anulación seña reserva 2026", RupiFactory.Escalar<string>(
            $"SELECT concept FROM resident_account_entries WHERE resident_id={residente} AND cash_movement_id={id} AND entry_type='cargo'"));
    }

    // La pantalla de caja elige la unidad de gestión: quien tiene "ver" en caja puede listar las unidades (solo leer), pero no crear.
    [Fact]
    public async Task Caja_ConSoloVerEnCaja_PuedeListarUnidadesPeroNoCrearlas()
    {
        var ver = await ConSoloVer();
        Assert.Equal(HttpStatusCode.OK, (await ver.GetAsync("/api/business-units?tamano=100")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsJsonAsync("/api/business-units", new { name = "Otra", unitType = "residencia" })).StatusCode);
    }

    [Fact]
    public async Task NoSeBorraNada_NoExisteEndpointDeBorrado()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/cash-movements", Efectivo()));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"/api/cash-movements/{id}")).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements"));
    }
}
