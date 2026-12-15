using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07b1 (pantalla): GET /api/residents/{id}/collections/context. Lo que necesita el formulario de cobranza y nada más: el residente, la unidad de su cama,
/// su saldo (cargos menos pagos) y solo las listas de lectura (unidades activas, operaciones de ingreso activas, monedas, cuentas bancarias activas).
/// Módulo cuotas, permiso ver; no abre nada de configuración ni de caja. Datos inventados.</summary>
public class CobranzaContextoTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _cobro, _egreso, _moneda, _banco, _residente;

    public CobranzaContextoTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo contexto','residencia',true) RETURNING id");
        RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia cerrada','residencia',false) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        var egresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos demo',false,true,false) RETURNING id");
        _cobro = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro en efectivo',true,true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro viejo',false,true) RETURNING id");
        _egreso = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({egresos},'Pago de servicio',true,true) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _banco = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta Banco A',true) RETURNING id");
        RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta vieja',false) RETURNING id");
        _residente = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Contexto',300,true) RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private async Task<HttpClient> ConModulo(string usuario, string modulo, bool ver, bool modificar)
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, usuario, "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, modulo, ver, modificar);
        return await _f.ClienteConSesion(usuario, "ClaveDePrueba-2026");
    }
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string Ruta(int id) => $"/api/residents/{id}/collections/context";
    private void Cama()
    {
        var hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({_unidad},'H1','doble','femenino') RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({hab},'C1',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({_residente},{cama},'2026-12-01') RETURNING id");
    }
    private void Asiento(string tipo, decimal importe) => RupiFactory.Escalar<int>(
        $"INSERT INTO resident_account_entries(resident_id,entry_date,concept,entry_type,amount) VALUES ({_residente},'2026-12-05','Asiento de prueba','{tipo}',{importe.ToString(System.Globalization.CultureInfo.InvariantCulture)}) RETURNING id");

    [Fact]
    public async Task Contexto_ConPermisoCuotasVer_DevuelveResidenteUnidadSaldoYListasDeLectura()
    {
        Cama();
        var cuotas = await ConModulo("solo_cuotas", "cuotas", true, false);
        var r = await cuotas.GetAsync(Ruta(_residente));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("Ana Contexto", j.GetProperty("residentName").GetString());
        Assert.True(j.GetProperty("isActive").GetBoolean());
        Assert.Equal(_unidad, j.GetProperty("businessUnitId").GetInt32());
        Assert.Equal(0m, j.GetProperty("balance").GetDecimal());
        // Listas: solo lo activo y, de las operaciones, solo ingresos.
        var unidades = j.GetProperty("units").EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(new[] { _unidad }, unidades);
        var ops = j.GetProperty("operations").EnumerateArray().ToList();
        Assert.Equal(new[] { _cobro }, ops.Select(x => x.GetProperty("id").GetInt32()).ToArray());
        Assert.True(ops[0].GetProperty("isCash").GetBoolean());
        Assert.DoesNotContain(ops, x => x.GetProperty("id").GetInt32() == _egreso);
        Assert.Equal(new[] { _moneda }, j.GetProperty("currencies").EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToArray());
        Assert.Equal(new[] { _banco }, j.GetProperty("bankAccounts").EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToArray());
    }

    [Fact]
    public async Task Contexto_ResidenteSinCama_UnidadNula_ResidenteInactivoSeAcepta_Inexistente404()
    {
        var admin = await Admin();
        var j = await Json(await admin.GetAsync(Ruta(_residente)));
        Assert.Equal(JsonValueKind.Null, j.GetProperty("businessUnitId").ValueKind);
        var baja = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Beto','De baja',300,false) RETURNING id");
        var r = await admin.GetAsync(Ruta(baja));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.False((await Json(r)).GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(Ruta(99999))).StatusCode);
    }

    // Quien tiene cuotas lee esas listas pero no modifica nada de configuración, caja ni unidades.
    [Fact]
    public async Task Contexto_ConSoloCuotas_NoPuedeModificarConfiguracionNiCajaNiUnidades()
    {
        var cuotas = await ConModulo("solo_cuotas2", "cuotas", true, true);
        Assert.Equal(HttpStatusCode.OK, (await cuotas.GetAsync(Ruta(_residente))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cuotas.PostAsJsonAsync("/api/currencies", new { code = "USD", name = "Dólar" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cuotas.PostAsJsonAsync("/api/bank-accounts", new { name = "Otra cuenta" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cuotas.PostAsJsonAsync("/api/business-units", new { name = "Otra", unitType = "residencia" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cuotas.PostAsJsonAsync("/api/cash-movements", new { businessUnitId = _unidad })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cuotas.GetAsync("/api/cash-operations")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cuotas.GetAsync("/api/bank-accounts")).StatusCode);
    }

    [Theory]
    [InlineData("caja")]
    [InlineData("configuracion")]
    [InlineData("residentes")]
    public async Task Contexto_SinPermisoDeCuotas_403_YSinSesion401(string modulo)
    {
        var otro = await ConModulo($"sin_cuotas_{modulo}", modulo, true, true);
        Assert.Equal(HttpStatusCode.Forbidden, (await otro.GetAsync(Ruta(_residente))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(Ruta(_residente))).StatusCode);
    }

    // El saldo es cargos menos pagos (positivo = debe), con una cobranza y una anulación incluidas.
    [Fact]
    public async Task Contexto_Saldo_EsCargosMenosPagos_ConCobranzaYAnulacion()
    {
        var admin = await Admin();
        Asiento("cargo", 500m);
        Asiento("pago", 200m);
        Assert.Equal(300m, (await Json(await admin.GetAsync(Ruta(_residente)))).GetProperty("balance").GetDecimal());

        var cobranza = await admin.PostAsJsonAsync($"/api/residents/{_residente}/collections", new
        {
            businessUnitId = _unidad, cashOperationId = _cobro, currencyId = _moneda, movementDate = "2026-12-10", period = "2026-12-01", amount = 100m, receiptNumber = "20"
        });
        Assert.Equal(HttpStatusCode.Created, cobranza.StatusCode);
        Assert.Equal(200m, (await Json(await admin.GetAsync(Ruta(_residente)))).GetProperty("balance").GetDecimal());

        var id = (await Json(cobranza)).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{id}/void", null)).StatusCode);
        Assert.Equal(300m, (await Json(await admin.GetAsync(Ruta(_residente)))).GetProperty("balance").GetDecimal());
    }

    // Pago mayor que la deuda: saldo a favor (negativo).
    [Fact]
    public async Task Contexto_Saldo_PagoMayorQueLaDeuda_QuedaNegativo()
    {
        var admin = await Admin();
        Asiento("cargo", 100m);
        Asiento("pago", 250m);
        Assert.Equal(-150m, (await Json(await admin.GetAsync(Ruta(_residente)))).GetProperty("balance").GetDecimal());
    }
}
