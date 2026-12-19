using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07c1 (consultar cuenta corriente): GET /api/residents/{id}/account. El saldo es DERIVADO y tiene una sola definición: cargos = importe de las cuotas
/// (monthly_fees, con la fecha de su período) + asientos 'cargo' (anulaciones); pagos = asientos 'pago'; saldo = cargos − pagos (positivo = debe). Los cargos de cuotas
/// se derivan de monthly_fees: nunca se crea un asiento 'cargo' con monthly_fee_id (ADR-012). Módulo cuotas, permiso ver. Datos inventados: cargo 300 y pago 200 = saldo 100 (spec).</summary>
public class CuentaCorrienteTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _cobro, _moneda, _residente, _otro;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public CuentaCorrienteTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo cuenta','residencia',true) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        _cobro = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro en efectivo',true,true) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _residente = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Cuenta',300,true) RETURNING id");
        _otro = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Beto','Cuenta',300,true) RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string Ruta(int id, string consulta = "") => $"/api/residents/{id}/account{consulta}";
    private static string N(decimal v) => v.ToString(Inv);

    /// <summary>Una cuota del residente en el mes dado (año 2027).</summary>
    private int Cuota(decimal importe, int mes = 1, int? residente = null, string estado = "pendiente") => RupiFactory.Escalar<int>(
        $"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({residente ?? _residente},'2027-{mes:00}-01','2027-{mes:00}-10','Cuota 2027-{mes:00}','cuota',{N(importe)},'{estado}') RETURNING id");

    private async Task<int> Cobranza(decimal importe, string fecha = "2027-01-15", int? residente = null)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync($"/api/residents/{residente ?? _residente}/collections", new
        {
            businessUnitId = _unidad, cashOperationId = _cobro, currencyId = _moneda, movementDate = fecha, period = "2027-01-01", amount = importe, receiptNumber = "15"
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await Json(r)).GetProperty("id").GetInt32();
    }

    private async Task<decimal> Saldo(int residente) => (await Json(await (await Admin()).GetAsync(Ruta(residente)))).GetProperty("balance").GetDecimal();

    // CA1 [normal] T-HU07c1-1: cargo 300 y pago 200 = saldo 100; se ven la cuota, el pago y el saldo acumulado.
    [Fact]
    public async Task HU07c1_AbreSuCuentaCorriente_Residente_VenCuotasPagosSaldo()
    {
        var cuota = Cuota(300m);
        await Cobranza(200m);
        var r = await (await Admin()).GetAsync(Ruta(_residente));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("Ana Cuenta", j.GetProperty("residentName").GetString());
        Assert.True(j.GetProperty("isActive").GetBoolean());
        Assert.Equal(300m, j.GetProperty("charges").GetDecimal());
        Assert.Equal(200m, j.GetProperty("payments").GetDecimal());
        Assert.Equal(100m, j.GetProperty("balance").GetDecimal());
        var items = j.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("cargo", items[0].GetProperty("kind").GetString());
        Assert.Equal(cuota, items[0].GetProperty("monthlyFeeId").GetInt32());
        Assert.Equal("2027-01-01", items[0].GetProperty("date").GetString());
        Assert.Equal("2027-01-10", items[0].GetProperty("dueDate").GetString());
        Assert.Equal("pendiente", items[0].GetProperty("status").GetString());
        Assert.Equal(300m, items[0].GetProperty("amount").GetDecimal());
        Assert.Equal(300m, items[0].GetProperty("balance").GetDecimal());
        Assert.Equal("pago", items[1].GetProperty("kind").GetString());
        Assert.Equal(200m, items[1].GetProperty("amount").GetDecimal());
        Assert.Equal(100m, items[1].GetProperty("balance").GetDecimal());
        Assert.Equal(JsonValueKind.Number, items[1].GetProperty("cashMovementId").ValueKind);
        Assert.Equal(2, j.GetProperty("total").GetInt32());
    }

    // CA2 [borde] T-HU07c1-2: sin movimientos, saldo cero y lista vacía.
    [Fact]
    public async Task HU07c1_Abre_ResidenteSinMovimientos_MuestraSaldoCero()
    {
        var j = await Json(await (await Admin()).GetAsync(Ruta(_residente)));
        Assert.Equal(0m, j.GetProperty("balance").GetDecimal());
        Assert.Equal(0m, j.GetProperty("charges").GetDecimal());
        Assert.Equal(0m, j.GetProperty("payments").GetDecimal());
        Assert.Empty(j.GetProperty("items").EnumerateArray());
        Assert.Equal(0, j.GetProperty("total").GetInt32());
    }

    // CA3 [error] T-HU07c1-3: sin permiso de ver cuotas se rechaza; con solo ver alcanza; otros módulos no.
    [Fact]
    public async Task HU07c1_IntentaAbrirla_UsuarioSinPermisoVer_Rechaza()
    {
        var admin = await Admin();
        async Task<HttpClient> Con(string u, string modulo, bool ver, bool mod)
        {
            var id = await _f.CrearUsuario(admin, u, "ClaveDePrueba-2026");
            await _f.Permisos(admin, id, modulo, ver, mod);
            return await _f.ClienteConSesion(u, "ClaveDePrueba-2026");
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("cc_caja", "caja", true, true)).GetAsync(Ruta(_residente))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("cc_resid", "residentes", true, true)).GetAsync(Ruta(_residente))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("cc_otro", "impuestos", true, true)).GetAsync(Ruta(_residente))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(Ruta(_residente))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await Con("cc_ver", "cuotas", true, false)).GetAsync(Ruta(_residente))).StatusCode);
    }

    [Fact]
    public async Task HU07c1_Abre_ResidenteInexistente_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await (await Admin()).GetAsync(Ruta(999999))).StatusCode);
    }

    // Solo se ven los movimientos de ese residente.
    [Fact]
    public async Task HU07c1_Abre_NoMezclaLosMovimientosDeOtroResidente()
    {
        Cuota(300m);
        Cuota(900m, 1, _otro);
        await Cobranza(50m, residente: _otro);
        var j = await Json(await (await Admin()).GetAsync(Ruta(_residente)));
        Assert.Equal(300m, j.GetProperty("balance").GetDecimal());
        Assert.Equal(1, j.GetProperty("total").GetInt32());
    }

    // Anulación de una cobranza: el pago sigue en la lista y la anulación asienta un cargo igual; el saldo vuelve a lo que era.
    [Fact]
    public async Task HU07c1_Abre_ConCobranzaAnulada_VeElPagoYSuAnulacionYElSaldoVuelve()
    {
        Cuota(300m);
        var mov = await Cobranza(100m);
        Assert.Equal(200m, await Saldo(_residente));
        Assert.Equal(HttpStatusCode.OK, (await (await Admin()).PostAsync($"/api/cash-movements/{mov}/void", null)).StatusCode);
        var j = await Json(await (await Admin()).GetAsync(Ruta(_residente)));
        Assert.Equal(300m, j.GetProperty("balance").GetDecimal());
        Assert.Equal(400m, j.GetProperty("charges").GetDecimal());
        Assert.Equal(100m, j.GetProperty("payments").GetDecimal());
        var items = j.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, items.Count);
        Assert.Contains(items, i => i.GetProperty("kind").GetString() == "cargo" && i.GetProperty("concept").GetString()!.StartsWith("Anulación cobranza"));
        Assert.Equal(300m, items[^1].GetProperty("balance").GetDecimal());
    }

    // Pago mayor que la deuda: saldo a favor (negativo).
    [Fact]
    public async Task HU07c1_Abre_PagoMayorQueLaDeuda_SaldoAFavor()
    {
        Cuota(300m);
        await Cobranza(500m);
        Assert.Equal(-200m, await Saldo(_residente));
    }

    // Una cuota pagada también es un cargo: lo que la cancela es el pago, no su estado.
    [Fact]
    public async Task HU07c1_Abre_CuotaPagadaSigueSiendoCargo()
    {
        Cuota(300m, 1, null, "pagada");
        await Cobranza(300m);
        var j = await Json(await (await Admin()).GetAsync(Ruta(_residente)));
        Assert.Equal(300m, j.GetProperty("charges").GetDecimal());
        Assert.Equal(0m, j.GetProperty("balance").GetDecimal());
    }

    // Cuota editada: el saldo se deriva de monthly_fees, así que un cambio de importe se ve solo (sin asientos que ajustar).
    [Fact]
    public async Task HU07c1_Abre_CuotaConImporteCambiado_ElSaldoSeAjustaSolo()
    {
        var cuota = Cuota(300m);
        await Cobranza(200m);
        Assert.Equal(100m, await Saldo(_residente));
        RupiFactory.Escalar<int>($"UPDATE monthly_fees SET amount=350 WHERE id={cuota} RETURNING id");
        Assert.Equal(150m, await Saldo(_residente));
        var editar = await (await Admin()).PutAsJsonAsync($"/api/fees/{cuota}", new { dueDate = "2027-01-20", concept = "Cuota enero corregida" });
        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        var j = await Json(await (await Admin()).GetAsync(Ruta(_residente)));
        Assert.Equal(150m, j.GetProperty("balance").GetDecimal());
        Assert.Equal("Cuota enero corregida", j.GetProperty("items")[0].GetProperty("concept").GetString());
        Assert.Equal("2027-01-20", j.GetProperty("items")[0].GetProperty("dueDate").GetString());
    }

    // Orden estable: por fecha; con la misma fecha primero el cargo y después el pago; el saldo acumulado nunca depende del orden de carga.
    [Fact]
    public async Task HU07c1_Abre_MismaFecha_PrimeroElCargoYDespuesElPago()
    {
        await Cobranza(100m, "2027-01-01");
        Cuota(300m);
        var items = (await Json(await (await Admin()).GetAsync(Ruta(_residente)))).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("cargo", items[0].GetProperty("kind").GetString());
        Assert.Equal("pago", items[1].GetProperty("kind").GetString());
        Assert.Equal(300m, items[0].GetProperty("balance").GetDecimal());
        Assert.Equal(200m, items[1].GetProperty("balance").GetDecimal());
    }

    // Paginación: el saldo acumulado de cada fila es el de toda la cuenta, no el de su página.
    [Fact]
    public async Task HU07c1_Abre_Paginada_ElSaldoAcumuladoEsCorrectoEntrePaginas()
    {
        for (var m = 1; m <= 5; m++) Cuota(100m, m);
        var admin = await Admin();
        var p1 = await Json(await admin.GetAsync(Ruta(_residente, "?pagina=1&tamano=2")));
        var p2 = await Json(await admin.GetAsync(Ruta(_residente, "?pagina=2&tamano=2")));
        var p3 = await Json(await admin.GetAsync(Ruta(_residente, "?pagina=3&tamano=2")));
        Assert.Equal(5, p1.GetProperty("total").GetInt32());
        Assert.Equal(new[] { 100m, 200m }, p1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("balance").GetDecimal()).ToArray());
        Assert.Equal(new[] { 300m, 400m }, p2.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("balance").GetDecimal()).ToArray());
        Assert.Equal(new[] { 500m }, p3.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("balance").GetDecimal()).ToArray());
        Assert.Equal(500m, p1.GetProperty("balance").GetDecimal()); // el saldo del encabezado es el total, en cualquier página
        Assert.Equal(3, p3.GetProperty("pagina").GetInt32());
        Assert.Equal(2, p3.GetProperty("tamano").GetInt32());
    }

    [Theory]
    [InlineData("?pagina=0")]
    [InlineData("?pagina=abc")]
    [InlineData("?tamano=abc")]
    public async Task HU07c1_Abre_PaginacionInvalida_400(string consulta)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await (await Admin()).GetAsync(Ruta(_residente, consulta))).StatusCode);
    }

    // Igual que el resto de las listas: un tamaño fuera de rango se acota (1 a 100), no se rechaza.
    [Theory]
    [InlineData("?tamano=0", 1)]
    [InlineData("?tamano=100000", 100)]
    public async Task HU07c1_Abre_TamanoFueraDeRango_SeAcota(string consulta, int esperado)
    {
        var r = await (await Admin()).GetAsync(Ruta(_residente, consulta));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(esperado, (await Json(r)).GetProperty("tamano").GetInt32());
    }

    // El contexto de la cobranza (HU07b1) usa la MISMA definición del saldo: antes ignoraba las cuotas y mostraba «a favor» a quien debía.
    [Fact]
    public async Task HU07c1_ContextoDeCobranza_UsaElMismoSaldoQueLaCuentaCorriente()
    {
        Cuota(300m);
        await Cobranza(200m);
        var ctx = await Json(await (await Admin()).GetAsync($"/api/residents/{_residente}/collections/context"));
        Assert.Equal(100m, ctx.GetProperty("balance").GetDecimal());
        Assert.Equal(await Saldo(_residente), ctx.GetProperty("balance").GetDecimal());
    }

    // ADR-012: los cargos de cuotas se derivan de monthly_fees; ningún flujo crea un asiento 'cargo' con monthly_fee_id (contaría dos veces).
    [Fact]
    public async Task HU07c1_NingunFlujoCreaUnAsientoCargoConCuota()
    {
        var admin = await Admin();
        var hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({_unidad},'H1','doble','femenino') RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({hab},'C1',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({_residente},{cama},'2027-01-01') RETURNING id");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-02-01" })).StatusCode);
        var cuota = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={_residente} ORDER BY id LIMIT 1");
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/fees/{cuota}", new { dueDate = "2027-02-12", concept = "Cuota corregida" })).StatusCode);
        var mov = await Cobranza(100m, "2027-02-15");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/collections/{mov}/apply", new { applications = new[] { new { monthlyFeeId = cuota, amount = 100m } } })).StatusCode);
        var otra = await Cobranza(50m, "2027-02-16");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{otra}/void", null)).StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries WHERE entry_type='cargo' AND monthly_fee_id IS NOT NULL"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries WHERE monthly_fee_id IS NOT NULL"));
        // Y el saldo ya cuenta la cuota generada: cuota 300 + anulación 50 − pagos 150 = 200.
        Assert.Equal(200m, await Saldo(_residente));
    }

    // ADR-012 también para la semilla de pruebas: src/db/seed-test.sql no puede traer un asiento 'cargo' ligado a una cuota (esa cuota se contaría dos veces).
    [Fact]
    public void HU07c1_LaSemillaDePruebas_NoTraeAsientosCargoConCuota()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "src", "db", "seed-test.sql"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var lineas = File.ReadAllLines(Path.Combine(dir!.FullName, "src", "db", "seed-test.sql")).Where(l => l.Contains("INSERT INTO resident_account_entries"));
        // Cada fila es (residente, cuota, movimiento, fecha, concepto, tipo, importe): un cargo con cuota sería «(n,m,...,'cargo',...)».
        var cargoConCuota = new System.Text.RegularExpressions.Regex(@"\(\s*\d+\s*,\s*\d+\s*,[^()]*'cargo'");
        Assert.DoesNotContain(lineas, l => cargoConCuota.IsMatch(l));
    }

    // Origen de cada fila de la cuenta (derivado, sin columna nueva): para que un descuento o un interés no se confunda con plata cobrada ni con una anulación.
    // cuota (monthly_fees) · cobranza (pago con movimiento de caja) · anulacion (cargo con movimiento) · descuento (pago sin movimiento) · interes (cargo sin cuota ni movimiento).
    [Fact]
    public async Task HU07c1_CadaFila_TraeSuOrigen_CuotaCobranzaAnulacionDescuentoInteres()
    {
        var admin = await Admin();
        Cuota(300m);
        await Cobranza(100m, "2027-01-15");
        var anulada = await Cobranza(40m, "2027-01-16");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{anulada}/void", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync($"/api/residents/{_residente}/entries", new { kind = "descuento", amount = 10m, concept = "Descuento", date = "2027-01-17" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync($"/api/residents/{_residente}/entries", new { kind = "interes", amount = 5m, concept = "Interés", date = "2027-01-18" })).StatusCode);
        var items = (await Json(await admin.GetAsync(Ruta(_residente)))).GetProperty("items").EnumerateArray().ToList();
        string Origen(string concepto) => items.Single(i => i.GetProperty("concept").GetString()!.StartsWith(concepto)).GetProperty("origin").GetString()!;
        Assert.Equal("cuota", Origen("Cuota 2027-01"));
        Assert.Equal("descuento", Origen("Descuento"));
        Assert.Equal("interes", Origen("Interés"));
        var origenes = items.Select(i => i.GetProperty("origin").GetString()).ToList();
        Assert.Equal(2, origenes.Count(o => o == "cobranza"));      // la cobranza de 100 y la de 40 (después anulada)
        Assert.Equal(1, origenes.Count(o => o == "anulacion"));
        Assert.Equal(6, origenes.Count);
    }
}
