using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07b2, pantalla: GET /api/collections/{id}/apply trae lo que necesita la pantalla de aplicar: la cobranza (importe, aplicado, restante) y las cuotas
/// pendientes del residente CON SU SALDO (importe menos lo aplicado de cualquier cobranza), no el importe. Módulo cuotas, ver. Datos inventados.</summary>
public class CobranzaAplicarContextoTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _cobro, _moneda, _residente, _otro;
    private int _periodo;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public CobranzaAplicarContextoTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo ctx','residencia',true) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        _cobro = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro en efectivo',true,true) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _residente = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Contexto',300,true) RETURNING id");
        _otro = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Beto','Contexto',300,true) RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private int Cuota(decimal importe, int? residente = null, string estado = "pendiente")
    {
        var mes = ++_periodo;
        var anio = 2027 + (mes - 1) / 12;
        var m = (mes - 1) % 12 + 1;
        return RupiFactory.Escalar<int>($"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({residente ?? _residente},'{anio}-{m:00}-01','{anio}-{m:00}-10','Cuota de prueba {mes}','cuota',{importe.ToString(Inv)},'{estado}') RETURNING id");
    }
    private async Task<int> Cobranza(decimal importe, int? residente = null)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync($"/api/residents/{residente ?? _residente}/collections", new
        {
            businessUnitId = _unidad, cashOperationId = _cobro, currencyId = _moneda, movementDate = "2026-12-10", period = "2026-12-01", amount = importe, receiptNumber = "15"
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await Json(r)).GetProperty("id").GetInt32();
    }
    private static string Ruta(int mov) => $"/api/collections/{mov}/apply";

    [Fact]
    public async Task HU07b2Ctx_Consulta_CobranzaConCuotas_TraeRestanteYSaldoPorCuota()
    {
        var admin = await Admin();
        var a = Cuota(300m);
        var b = Cuota(300m);
        var pagada = Cuota(300m, estado: "pagada");
        var ajena = Cuota(300m, _otro);
        var mov = await Cobranza(200m);
        var otra = await Cobranza(100m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(otra), new { applications = new[] { new { monthlyFeeId = a, amount = 100m } } })).StatusCode);

        var r = await admin.GetAsync(Ruta(mov));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("Ana Contexto", j.GetProperty("residentName").GetString());
        Assert.Equal(200m, j.GetProperty("amount").GetDecimal());
        Assert.Equal(0m, j.GetProperty("applied").GetDecimal());
        Assert.Equal(200m, j.GetProperty("remaining").GetDecimal());
        var cuotas = j.GetProperty("fees").EnumerateArray().ToList();
        Assert.Equal(new[] { a, b }, cuotas.Select(c => c.GetProperty("id").GetInt32()).ToArray());
        Assert.DoesNotContain(cuotas, c => new[] { pagada, ajena }.Contains(c.GetProperty("id").GetInt32()));
        Assert.Equal(300m, cuotas[0].GetProperty("amount").GetDecimal());
        Assert.Equal(100m, cuotas[0].GetProperty("applied").GetDecimal());
        Assert.Equal(200m, cuotas[0].GetProperty("balance").GetDecimal());
        Assert.Equal(300m, cuotas[1].GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task HU07b2Ctx_Consulta_ConLoYaAplicado_RestanteBajaYCuotaSinSaldoNoApareceNiLaDeImporteCero()
    {
        var admin = await Admin();
        var a = Cuota(300m);
        var cero = Cuota(0m);
        var mov = await Cobranza(200m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(mov), new { applications = new[] { new { monthlyFeeId = a, amount = 150m } } })).StatusCode);
        var j = await Json(await admin.GetAsync(Ruta(mov)));
        Assert.Equal(150m, j.GetProperty("applied").GetDecimal());
        Assert.Equal(50m, j.GetProperty("remaining").GetDecimal());
        var ids = j.GetProperty("fees").EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ToArray();
        Assert.DoesNotContain(a, ids); // esta cobranza ya se aplicó a «a»: no se ofrece de nuevo (menor del Probador)
        Assert.DoesNotContain(cero, ids);
        var otra = await Cobranza(100m);
        var laOtra = (await Json(await admin.GetAsync(Ruta(otra)))).GetProperty("fees").EnumerateArray().ToList();
        Assert.Equal(150m, laOtra.Single(c => c.GetProperty("id").GetInt32() == a).GetProperty("balance").GetDecimal()); // para otra cobranza, su saldo ya descuenta lo aplicado
    }

    [Fact]
    public async Task HU07b2Ctx_Consulta_CobranzaInexistenteAnuladaOQueNoEsDeResidente_Rechaza()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(Ruta(999999))).StatusCode);
        var mov = await Cobranza(100m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{mov}/void", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.GetAsync(Ruta(mov))).StatusCode);
        var suelto = RupiFactory.Escalar<int>($"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided) VALUES ({_unidad},{_cobro},{_moneda},'2026-12-10','efectivo',100,false) RETURNING id");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.GetAsync(Ruta(suelto))).StatusCode);
    }

    [Fact]
    public async Task HU07b2Ctx_Consulta_Permisos_VerCuotasAlcanza_CajaOSinSesionNo()
    {
        var admin = await Admin();
        var mov = await Cobranza(100m);
        async Task<HttpClient> Con(string u, string modulo)
        {
            var id = await _f.CrearUsuario(admin, u, "ClaveDePrueba-2026");
            await _f.Permisos(admin, id, modulo, true, true);
            return await _f.ClienteConSesion(u, "ClaveDePrueba-2026");
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("solo_caja_x", "caja")).GetAsync(Ruta(mov))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(Ruta(mov))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await Con("cuotas_x", "cuotas")).GetAsync(Ruta(mov))).StatusCode);
    }

    // Menor del Probador: una cuota a la que ESTA cobranza ya se aplicó no se ofrece (aplicarla otra vez daría 409). Otra cobranza sí puede aplicarse a la misma cuota.
    [Fact]
    public async Task HU07b2Ctx_Consulta_CuotaYaAplicadaPorEstaCobranza_NoSeOfrece_PeroSiParaOtraCobranza()
    {
        var admin = await Admin();
        var a = Cuota(300m);
        var b = Cuota(300m);
        var mov = await Cobranza(400m);
        var otra = await Cobranza(100m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(mov), new { applications = new[] { new { monthlyFeeId = a, amount = 100m } } })).StatusCode);
        var estaCobranza = (await Json(await admin.GetAsync(Ruta(mov)))).GetProperty("fees").EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ToArray();
        Assert.Equal(new[] { b }, estaCobranza);
        var laOtra = (await Json(await admin.GetAsync(Ruta(otra)))).GetProperty("fees").EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ToArray();
        Assert.Equal(new[] { a, b }, laOtra);
    }
}
