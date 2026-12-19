using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU03b (cuadro mensual, CU34): GET /api/reports/monthly?period=aaaa-mm&amp;unitId=&amp;type= resume los movimientos de caja del mes por tipo (ingreso o egreso),
/// grupo y operación, con la cantidad y el importe de cada concepto y los totales por moneda (las monedas no se suman entre sí). Un movimiento anulado no suma ni cuenta.
/// Módulo informes, permiso ver. Datos inventados: un mes con 4 ingresos y 3 egresos (spec).</summary>
public class CuadroMensualTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _otra, _ars, _usd, _ingresos, _egresos;
    private int _opCuotas, _opSena, _opOtros, _opLuz, _opSueldos;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static string N(decimal v) => v.ToString(Inv);

    public CuadroMensualTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _f.CreateClient();   // arranca el servidor: crea al administrador, que figura como quien anula
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo mensual','residencia',true) RETURNING id");
        _otra = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Otra residencia mensual','residencia',true) RETURNING id");
        _ars = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') ON CONFLICT (code) DO UPDATE SET name=EXCLUDED.name RETURNING id");
        _usd = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('USD','Dólar') ON CONFLICT (code) DO UPDATE SET name=EXCLUDED.name RETURNING id");
        _ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos mensual',false,true,true) RETURNING id");
        _egresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos mensual',false,true,false) RETURNING id");
        _opCuotas = Op(_ingresos, "Cobro de cuotas"); _opSena = Op(_ingresos, "Seña"); _opOtros = Op(_ingresos, "Otros ingresos");
        _opLuz = Op(_egresos, "Luz"); _opSueldos = Op(_egresos, "Sueldos");
    }

    public void Dispose() => _f.Dispose();

    private int Op(int grupo, string nombre) => RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({grupo},'{nombre}',true,true) RETURNING id");
    private int Mov(int unidad, int op, decimal importe, string fecha, int? moneda = null, bool anulado = false) => RupiFactory.Escalar<int>(
        $"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided,voided_at,voided_by) VALUES ({unidad},{op},{moneda ?? _ars},'{fecha}','efectivo',{N(importe)},{(anulado ? "true" : "false")},{(anulado ? "'2026-03-20 10:00'" : "NULL")},{(anulado ? "(SELECT MIN(id) FROM users)" : "NULL")}) RETURNING id");
    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Marzo de 2026 en la residencia demo: 4 ingresos (cuotas 100 y 200, seña 50, otros 25) y 3 egresos (luz 80 y 20, sueldos 500). Además: un ingreso anulado de 999,
    /// movimientos de febrero y abril (no son del mes), uno de otra residencia y uno en dólares.</summary>
    private void Datos()
    {
        Mov(_unidad, _opCuotas, 100m, "2026-03-01"); Mov(_unidad, _opCuotas, 200m, "2026-03-15"); Mov(_unidad, _opSena, 50m, "2026-03-20"); Mov(_unidad, _opOtros, 25m, "2026-03-31");
        Mov(_unidad, _opLuz, 80m, "2026-03-05"); Mov(_unidad, _opLuz, 20m, "2026-03-06"); Mov(_unidad, _opSueldos, 500m, "2026-03-10");
        Mov(_unidad, _opCuotas, 999m, "2026-03-12", anulado: true);
        Mov(_unidad, _opCuotas, 7m, "2026-02-28"); Mov(_unidad, _opCuotas, 8m, "2026-04-01");
        Mov(_otra, _opCuotas, 1000m, "2026-03-10");
    }

    private static JsonElement Linea(JsonElement j, string operacion, string moneda = "ARS") =>
        j.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("operation").GetString() == operacion && i.GetProperty("currency").GetString() == moneda);
    private static JsonElement Total(JsonElement j, string moneda = "ARS") =>
        j.GetProperty("totales").EnumerateArray().Single(t => t.GetProperty("currency").GetString() == moneda);

    // CA1 [normal] T-HU03b-1: de una residencia y un mes se ve el resumen de ingresos y egresos con el detalle de cada concepto.
    [Fact]
    public async Task HU03b_Consulta_Mes_VeResumenIngresosEgresosConDetallePorConcepto()
    {
        Datos();
        var r = await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-03&unitId={_unidad}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("2026-03", j.GetProperty("period").GetString());
        var cuotas = Linea(j, "Cobro de cuotas");
        Assert.Equal(2, cuotas.GetProperty("count").GetInt32());
        Assert.Equal(300m, cuotas.GetProperty("amount").GetDecimal());   // el anulado de 999 y los de otros meses no suman
        Assert.True(cuotas.GetProperty("isIncome").GetBoolean());
        Assert.Equal("Ingresos mensual", cuotas.GetProperty("group").GetString());
        Assert.Equal(50m, Linea(j, "Seña").GetProperty("amount").GetDecimal());
        Assert.Equal(25m, Linea(j, "Otros ingresos").GetProperty("amount").GetDecimal());
        var luz = Linea(j, "Luz");
        Assert.Equal(2, luz.GetProperty("count").GetInt32());
        Assert.Equal(100m, luz.GetProperty("amount").GetDecimal());
        Assert.False(luz.GetProperty("isIncome").GetBoolean());
        Assert.Equal(500m, Linea(j, "Sueldos").GetProperty("amount").GetDecimal());
        var t = Total(j);
        Assert.Equal(375m, t.GetProperty("ingresos").GetDecimal());
        Assert.Equal(600m, t.GetProperty("egresos").GetDecimal());
        Assert.Equal(-225m, t.GetProperty("neto").GetDecimal());
        // Primero los ingresos y después los egresos; 4 ingresos y 3 egresos en total.
        var tipos = j.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("isIncome").GetBoolean()).ToList();
        Assert.Equal(tipos.OrderByDescending(x => x).ToList(), tipos);
        Assert.Equal(7, j.GetProperty("items").EnumerateArray().Sum(i => i.GetProperty("count").GetInt32()));
        Assert.Equal(1, j.GetProperty("voidedCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, j.GetProperty("message").ValueKind);
    }

    // Los límites del mes (día 1 y último día) entran; el día anterior y el siguiente, no.
    [Fact]
    public async Task HU03b_Consulta_LosLimitesDelMes_EntranYLosVecinosNo()
    {
        Datos();
        var febrero = await Json(await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-02&unitId={_unidad}"));
        Assert.Equal(7m, Total(febrero).GetProperty("ingresos").GetDecimal());
        var abril = await Json(await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-04&unitId={_unidad}"));
        Assert.Equal(8m, Total(abril).GetProperty("ingresos").GetDecimal());
    }

    // Sin elegir residencia se suman todas; con la residencia, solo esa.
    [Fact]
    public async Task HU03b_Consulta_SinResidencia_SumaTodasYConResidenciaSoloEsa()
    {
        Datos();
        var todas = await Json(await (await Admin()).GetAsync("/api/reports/monthly?period=2026-03"));
        Assert.Equal(1375m, Total(todas).GetProperty("ingresos").GetDecimal());
        var otra = await Json(await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-03&unitId={_otra}"));
        Assert.Equal(1000m, Total(otra).GetProperty("ingresos").GetDecimal());
        Assert.Equal(0m, Total(otra).GetProperty("egresos").GetDecimal());
    }

    // El tipo filtra: con «ingreso» no aparecen egresos ni en las líneas ni en el total.
    [Fact]
    public async Task HU03b_Consulta_FiltroPorTipo_SoloEseTipo()
    {
        Datos();
        var ing = await Json(await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-03&unitId={_unidad}&type=ingreso"));
        Assert.All(ing.GetProperty("items").EnumerateArray(), i => Assert.True(i.GetProperty("isIncome").GetBoolean()));
        Assert.Equal(375m, Total(ing).GetProperty("ingresos").GetDecimal());
        Assert.Equal(0m, Total(ing).GetProperty("egresos").GetDecimal());
        var egr = await Json(await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-03&unitId={_unidad}&type=egreso"));
        Assert.All(egr.GetProperty("items").EnumerateArray(), i => Assert.False(i.GetProperty("isIncome").GetBoolean()));
        Assert.Equal(3, egr.GetProperty("items").EnumerateArray().Sum(i => i.GetProperty("count").GetInt32()));
        Assert.Equal(600m, Total(egr).GetProperty("egresos").GetDecimal());
    }

    // Las monedas no se suman entre sí: cada una tiene sus líneas y su total.
    [Fact]
    public async Task HU03b_Consulta_DosMonedas_NoSeSumanEntreSi()
    {
        Datos();
        Mov(_unidad, _opCuotas, 10m, "2026-03-03", moneda: _usd);
        var j = await Json(await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-03&unitId={_unidad}"));
        Assert.Equal(2, j.GetProperty("totales").GetArrayLength());
        Assert.Equal(10m, Total(j, "USD").GetProperty("ingresos").GetDecimal());
        Assert.Equal(375m, Total(j).GetProperty("ingresos").GetDecimal());
        Assert.Equal(10m, Linea(j, "Cobro de cuotas", "USD").GetProperty("amount").GetDecimal());
        Assert.Equal(300m, Linea(j, "Cobro de cuotas").GetProperty("amount").GetDecimal());
    }

    // Un movimiento anulado no suma ni cuenta, y se informa cuántos quedaron afuera.
    [Fact]
    public async Task HU03b_Consulta_MovimientoAnulado_NoSumaNiCuenta()
    {
        Mov(_unidad, _opCuotas, 100m, "2026-03-01");
        Mov(_unidad, _opCuotas, 40m, "2026-03-02", anulado: true);
        var j = await Json(await (await Admin()).GetAsync("/api/reports/monthly?period=2026-03"));
        Assert.Equal(1, Linea(j, "Cobro de cuotas").GetProperty("count").GetInt32());
        Assert.Equal(100m, Total(j).GetProperty("ingresos").GetDecimal());
        Assert.Equal(1, j.GetProperty("voidedCount").GetInt32());
    }

    // CA2 [borde] T-HU03b-2: un período sin movimientos devuelve vacío con mensaje.
    [Fact]
    public async Task HU03b_Consulta_PeriodoSinMovimientos_VacioConMensaje()
    {
        Datos();
        var r = await (await Admin()).GetAsync($"/api/reports/monthly?period=2026-01&unitId={_unidad}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(0, j.GetProperty("items").GetArrayLength());
        Assert.Equal(0, j.GetProperty("totales").GetArrayLength());
        Assert.Equal("No hay movimientos en el período", j.GetProperty("message").GetString());
    }

    // Un mes con solo anulados también está vacío (nada suma), pero dice cuántos se dejaron afuera.
    [Fact]
    public async Task HU03b_Consulta_SoloAnulados_VacioConMensajeYCantidadDeAnulados()
    {
        Mov(_unidad, _opCuotas, 40m, "2026-03-02", anulado: true);
        var j = await Json(await (await Admin()).GetAsync("/api/reports/monthly?period=2026-03"));
        Assert.Equal(0, j.GetProperty("items").GetArrayLength());
        Assert.Equal("No hay movimientos en el período", j.GetProperty("message").GetString());
        Assert.Equal(1, j.GetProperty("voidedCount").GetInt32());
    }

    // CA3 [error] T-HU03b-3: un período inválido, un tipo inválido o una residencia inválida se rechazan.
    [Theory]
    [InlineData("")]
    [InlineData("x")]
    [InlineData("2026-13")]
    [InlineData("2026-00")]
    [InlineData("2026-3")]
    [InlineData("2026-03-15")]
    [InlineData("1999-12")]
    [InlineData("2101-01")]
    public async Task HU03b_Consulta_PeriodoInvalido_Rechaza(string periodo)
    {
        var r = await (await Admin()).GetAsync($"/api/reports/monthly?period={Uri.EscapeDataString(periodo)}");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("period", j.GetProperty("errores")[0].GetProperty("campo").GetString());
    }

    [Fact]
    public async Task HU03b_Consulta_SinPeriodo_Rechaza()
    {
        var r = await (await Admin()).GetAsync("/api/reports/monthly");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("El período es obligatorio", (await Json(r)).GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task HU03b_Consulta_TipoOResidenciaInvalidos_Rechaza()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/reports/monthly?period=2026-03&type=otro")).StatusCode);
        foreach (var mala in new[] { "x", "0", "-1" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"/api/reports/monthly?period=2026-03&unitId={mala}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/reports/monthly?period=2026-03&unitId=999999")).StatusCode);
    }

    [Fact]
    public async Task HU03b_Consulta_UsuarioSinPermisoVerInformes_Rechaza()
    {
        var admin = await Admin();
        async Task<HttpClient> Con(string u, string modulo)
        {
            var id = await _f.CrearUsuario(admin, u, "ClaveDePrueba-2026");
            await _f.Permisos(admin, id, modulo, true, false);
            return await _f.ClienteConSesion(u, "ClaveDePrueba-2026");
        }
        const string ruta = "/api/reports/monthly?period=2026-03";
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("m_caja", "caja")).GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await Con("m_inf", "informes")).GetAsync(ruta)).StatusCode);
    }
}
