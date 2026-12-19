using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU05 (flujo de caja): listado de movimientos de un rango de fechas, filtrable por canal o cuenta bancaria, con totales.
/// Datos de la spec: 3 movimientos en efectivo y 2 por banco en marzo de 2027. Datos inventados.</summary>
public class FlujoCajaTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _otraUnidad, _cobro, _pago, _moneda, _banco, _otroBanco;
    private const string Url = "/api/cash-movements";

    public FlujoCajaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo flujo','residencia',true) RETURNING id");
        _otraUnidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Kiosco demo flujo','kiosco',true) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        var egresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos demo',false,true,false) RETURNING id");
        _cobro = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro en efectivo',true,true) RETURNING id");
        _pago = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({egresos},'Pago por banco',true,false) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _banco = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta demo A',true) RETURNING id");
        _otroBanco = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta demo B',true) RETURNING id");
        // 3 en efectivo (ingresos 100, 200, 300) y 2 por banco (egresos 50 y 25), todos en marzo de 2027.
        Mov("2027-03-01", 100m, efectivo: true);
        Mov("2027-03-15", 200m, efectivo: true);
        Mov("2027-03-31", 300m, efectivo: true, unidad: _otraUnidad);
        Mov("2027-03-10", 50m, efectivo: false, banco: _banco);
        Mov("2027-03-20", 25m, efectivo: false, banco: _otroBanco);
    }

    public void Dispose() => _f.Dispose();

    private int Mov(string fecha, decimal importe, bool efectivo, int? banco = null, int? unidad = null, int? moneda = null)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return RupiFactory.Escalar<int>($@"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,bank_account_id,amount,receipt_number,is_voided,observations)
            VALUES ({unidad ?? _unidad},{(efectivo ? _cobro : _pago)},{moneda ?? _moneda},'{fecha}','{(efectivo ? "efectivo" : "banco")}',{(banco is null ? "NULL" : banco.ToString())},{importe.ToString(inv)},{(efectivo ? "'1'" : "NULL")},false,'Concepto de prueba') RETURNING id");
    }

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string Rango(string extra = "") => $"{Url}?from=2027-03-01&to=2027-03-31{extra}";

    // CA1 [normal] T-HU05-1: se ven solo los movimientos del canal y el total.
    [Fact]
    public async Task HU05_FiltraEfectivo_RangoDeFechas_VenSoloEsosMovimientosYSuTotal()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync(Rango("&channel=efectivo")));
        Assert.Equal(3, j.GetProperty("total").GetInt32());
        Assert.All(j.GetProperty("items").EnumerateArray(), i => Assert.Equal("efectivo", i.GetProperty("channel").GetString()));
        Assert.Equal(600m, j.GetProperty("ingresos").GetDecimal());
        Assert.Equal(0m, j.GetProperty("egresos").GetDecimal());
        Assert.Equal(600m, j.GetProperty("neto").GetDecimal());
    }

    [Fact]
    public async Task HU05_FiltraBanco_VenSoloLosDeBancoConEgresosYNetoNegativo()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync(Rango("&channel=banco")));
        Assert.Equal(2, j.GetProperty("total").GetInt32());
        Assert.Equal(75m, j.GetProperty("egresos").GetDecimal());
        Assert.Equal(-75m, j.GetProperty("neto").GetDecimal());
        Assert.Equal("Cuenta demo A", j.GetProperty("items")[0].GetProperty("bankAccount").GetString());
    }

    [Fact]
    public async Task HU05_FiltraPorCuentaBancaria_VenSoloLosDeEsaCuenta()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync(Rango($"&bankAccountId={_otroBanco}")));
        Assert.Equal(1, j.GetProperty("total").GetInt32());
        Assert.Equal(25m, j.GetProperty("egresos").GetDecimal());
        Assert.Equal(-25m, j.GetProperty("neto").GetDecimal());
    }

    [Fact]
    public async Task HU05_SinFiltroDeCanal_VenTodosOrdenadosPorFechaConIngresosEgresosYNeto()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync(Rango()));
        Assert.Equal(5, j.GetProperty("total").GetInt32());
        var fechas = j.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("date").GetString()).ToArray();
        Assert.Equal(fechas.OrderBy(x => x).ToArray(), fechas);
        Assert.Equal(600m, j.GetProperty("ingresos").GetDecimal());
        Assert.Equal(75m, j.GetProperty("egresos").GetDecimal());
        Assert.Equal(525m, j.GetProperty("neto").GetDecimal());
        var primero = j.GetProperty("items")[0];
        foreach (var campo in new[] { "id", "date", "unit", "operation", "group", "isIncome", "channel", "currency", "amount", "isVoided", "receiptNumber", "concept" })
            Assert.True(primero.TryGetProperty(campo, out _), campo);
    }

    // El rango incluye sus dos extremos.
    [Fact]
    public async Task HU05_RangoDeUnSoloDia_IncluyeLosExtremos()
    {
        var admin = await Admin();
        Assert.Equal(1, (await Json(await admin.GetAsync($"{Url}?from=2027-03-01&to=2027-03-01"))).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Json(await admin.GetAsync($"{Url}?from=2027-03-31&to=2027-03-31"))).GetProperty("total").GetInt32());
        Assert.Equal(0, (await Json(await admin.GetAsync($"{Url}?from=2027-02-01&to=2027-02-28"))).GetProperty("total").GetInt32());
    }

    // CA2 [borde] T-HU05-2: un rango sin movimientos da totales en cero.
    [Fact]
    public async Task HU05_RangoSinMovimientos_TotalesSonCero()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync($"{Url}?from=2030-01-01&to=2030-01-31&channel=efectivo"));
        Assert.Equal(0, j.GetProperty("total").GetInt32());
        Assert.Equal(0, j.GetProperty("items").GetArrayLength());
        Assert.Equal(0m, j.GetProperty("ingresos").GetDecimal());
        Assert.Equal(0m, j.GetProperty("egresos").GetDecimal());
        Assert.Equal(0m, j.GetProperty("neto").GetDecimal());
    }

    // CA3 [error] T-HU05-3: un rango invertido, faltante o inválido se rechaza señalando el campo.
    [Theory]
    [InlineData("?from=2027-03-31&to=2027-03-01", "from")]
    [InlineData("?to=2027-03-31", "from")]
    [InlineData("?from=2027-03-01", "to")]
    [InlineData("?from=ayer&to=2027-03-31", "from")]
    [InlineData("?from=2027-03-01&to=2027-13-40", "to")]
    [InlineData("?from=1999-12-31&to=2027-03-31", "from")]
    [InlineData("?from=2027-03-01&to=2101-01-01", "to")]
    [InlineData("?from=2027-03-01&to=2027-03-31&channel=cheque", "channel")]
    [InlineData("?from=2027-03-01&to=2027-03-31&channel=efectivo&bankAccountId=1", "bankAccountId")]
    [InlineData("?from=2027-03-01&to=2027-03-31&bankAccountId=abc", "bankAccountId")]
    [InlineData("?from=2027-03-01&to=2027-03-31&businessUnitId=-1", "businessUnitId")]
    public async Task HU05_Filtra_RangoInvertidoOParametroInvalido_Rechaza(string consulta, string campo)
    {
        var admin = await Admin();
        var r = await admin.GetAsync(Url + consulta);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await Json(r);
        Assert.False(string.IsNullOrWhiteSpace(j.GetProperty("mensaje").GetString()));
        Assert.Equal(campo, j.GetProperty("errores")[0].GetProperty("campo").GetString());
    }

    [Fact]
    public async Task HU05_MovimientoAnulado_SeMuestraYSumaCero()
    {
        var admin = await Admin();
        var id = Mov("2027-03-05", 999m, efectivo: true);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Url}/{id}/void", null)).StatusCode);
        var j = await Json(await admin.GetAsync(Rango("&channel=efectivo")));
        Assert.Equal(4, j.GetProperty("total").GetInt32());
        Assert.Equal(600m, j.GetProperty("ingresos").GetDecimal()); // el anulado no suma
        var fila = j.GetProperty("items").EnumerateArray().First(i => i.GetProperty("id").GetInt32() == id);
        Assert.True(fila.GetProperty("isVoided").GetBoolean());
        Assert.Equal(0m, fila.GetProperty("countedAmount").GetDecimal());
        Assert.Equal(999m, fila.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task HU05_FiltraPorUnidadYOperacion_Combinables()
    {
        var admin = await Admin();
        var porUnidad = await Json(await admin.GetAsync(Rango($"&businessUnitId={_otraUnidad}")));
        Assert.Equal(1, porUnidad.GetProperty("total").GetInt32());
        Assert.Equal(300m, porUnidad.GetProperty("ingresos").GetDecimal());
        var porOperacion = await Json(await admin.GetAsync(Rango($"&cashOperationId={_pago}")));
        Assert.Equal(2, porOperacion.GetProperty("total").GetInt32());
        var combinado = await Json(await admin.GetAsync(Rango($"&cashOperationId={_cobro}&businessUnitId={_unidad}&channel=efectivo")));
        Assert.Equal(2, combinado.GetProperty("total").GetInt32());
        Assert.Equal(300m, combinado.GetProperty("ingresos").GetDecimal());
    }

    // Los totales son de todo el filtro, no de la página.
    [Fact]
    public async Task HU05_Paginado_LosTotalesCubrenTodoElFiltro()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync(Rango("&tamano=2&pagina=2")));
        Assert.Equal(2, j.GetProperty("items").GetArrayLength());
        Assert.Equal(5, j.GetProperty("total").GetInt32());
        Assert.Equal(525m, j.GetProperty("neto").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(Rango("&pagina=0"))).StatusCode);
    }

    // Con más de una moneda no se suman pesos con otra moneda: totales por moneda y los generales quedan en null.
    [Fact]
    public async Task HU05_ConDosMonedas_TotalesPorMoneda_YGeneralesNull()
    {
        var admin = await Admin();
        var usd = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('USD','Dólar') RETURNING id");
        Mov("2027-03-07", 10m, efectivo: true, moneda: usd);
        var j = await Json(await admin.GetAsync(Rango()));
        Assert.Equal(JsonValueKind.Null, j.GetProperty("neto").ValueKind);
        var totales = j.GetProperty("totales").EnumerateArray().ToDictionary(t => t.GetProperty("currency").GetString()!, t => t.GetProperty("neto").GetDecimal());
        Assert.Equal(525m, totales["ARS"]);
        Assert.Equal(10m, totales["USD"]);
        var soloUsd = await Json(await admin.GetAsync(Rango($"&currencyId={usd}")));
        Assert.Equal(10m, soloUsd.GetProperty("neto").GetDecimal());
    }

    [Fact]
    public async Task HU05_ConsultaConSoloPermisoVer_Funciona_SinPermisoDa403_SinSesionDa401()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "lector_caja", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "caja", true, false);
        var ver = await _f.ClienteConSesion("lector_caja", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await ver.GetAsync(Rango())).StatusCode);
        await _f.Permisos(admin, id, "caja", false, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.GetAsync(Rango())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(Rango())).StatusCode);
    }
}
