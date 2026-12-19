using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU02b (actualizar cuotas en bloque): listado previo (CA4) y confirmación (CA1 a CA3, CA5). Datos de la spec: 5 residentes en 300 y 2 en 350.</summary>
public class CuotasEnBloqueTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _hab;
    private int _camas, _n;

    public CuotasEnBloqueTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        var u = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo bloque','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({u},'H1','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private int Residente(decimal cuota, bool activo = true, bool conCama = true)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var r = RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Res{++_n}','Demo',{cuota.ToString(inv)},{(activo ? "true" : "false")}) RETURNING id");
        if (conCama)
        {
            var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',true) RETURNING id");
            RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({r},{cama},'2027-01-01',{(activo ? "NULL" : "'2027-02-01'")}) RETURNING id");
        }
        return r;
    }

    /// <summary>Un cobro de caja con su operación, moneda y unidad (para aplicarlo a cuotas por SQL).</summary>
    private int Movimiento(decimal importe)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var unidad = RupiFactory.Escalar<int>("SELECT min(id) FROM business_units");
        var g = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos bloque',false,true,true) RETURNING id");
        var op = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({g},'Cobro bloque',true,true) RETURNING id");
        var mon = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        return RupiFactory.Escalar<int>($"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided) VALUES ({unidad},{op},{mon},'2027-03-02','efectivo',{importe.ToString(inv)},false) RETURNING id");
    }

    /// <summary>Datos de la spec: 5 activos en 300, 2 activos en 350, 1 inactivo en 300.</summary>
    private void DatosDeLaSpec()
    {
        for (var i = 0; i < 5; i++) Residente(300m);
        for (var i = 0; i < 2; i++) Residente(350m);
        Residente(300m, activo: false);
    }

    /// <summary>Ids de los residentes activos con esa cuota, como los devolvería el listado previo.</summary>
    private static int[] Ids(decimal cuota) => RupiFactory.Escalar<string>(
            $"SELECT coalesce(string_agg(id::text, ',' ORDER BY id), '') FROM residents WHERE is_active AND monthly_fee_amount={cuota.ToString(System.Globalization.CultureInfo.InvariantCulture)}")
        .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
    private static object Pedido(decimal actual = 300m, decimal nuevo = 310m, int[]? ids = null, string period = "2027-03-01") => new { currentAmount = actual, newAmount = nuevo, expectedIds = ids ?? Ids(actual), period };
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static int Con(decimal cuota, bool activos = true) => RupiFactory.Escalar<int>(
        $"SELECT count(*) FROM residents WHERE monthly_fee_amount={cuota.ToString(System.Globalization.CultureInfo.InvariantCulture)} AND is_active={(activos ? "true" : "false")}");

    // CA4 [normal] T-HU02b-4: el listado previo muestra solo los residentes activos con ese valor.
    [Fact]
    public async Task HU02b_ListadoPrevio_FiltroValor_MuestraResidentesActivosAfectadosConSuCuotaActual()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var j = await Json(await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300"));
        Assert.Equal(5, j.GetProperty("total").GetInt32());
        var items = j.GetProperty("items");
        Assert.Equal(5, items.GetArrayLength());
        foreach (var i in items.EnumerateArray())
        {
            Assert.Equal(300m, i.GetProperty("monthlyFeeAmount").GetDecimal());
            Assert.StartsWith("Demo, Res", i.GetProperty("residentName").GetString());
            Assert.True(i.GetProperty("id").GetInt32() > 0);
        }
        Assert.Equal(2, (await Json(await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=350"))).GetProperty("total").GetInt32());
        Assert.Equal(0, (await Json(await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=999"))).GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?currentAmount=")]
    [InlineData("?currentAmount=abc")]
    [InlineData("?currentAmount=0")]
    [InlineData("?currentAmount=-1")]
    [InlineData("?currentAmount=10000000000")]
    [InlineData("?currentAmount=1.555")]
    public async Task HU02b_ListadoPrevio_ValorActualFaltanteOInvalido_400(string consulta)
    {
        var admin = await Admin();
        var r = await admin.GetAsync("/api/residents/fee-bulk-update/preview" + consulta);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace((await Json(r)).GetProperty("mensaje").GetString()));
    }

    // CA1 [normal] T-HU02b-1: se confirma subir de 300 a 310 y todos los activos de 300 pasan a 310; los demás no cambian.
    [Fact]
    public async Task HU02b_ConfirmaSubir310_FiltroValorEjemplo300_TodasLasCuotasDeEseValor()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(5, j.GetProperty("actualizados").GetInt32());
        Assert.Contains("5 residentes", j.GetProperty("mensaje").GetString());
        Assert.Contains("300,00", j.GetProperty("mensaje").GetString());
        Assert.Contains("310,00", j.GetProperty("mensaje").GetString());
        Assert.Equal(5, Con(310m));
        Assert.Equal(0, Con(300m));               // ya no quedan activos en 300
        Assert.Equal(1, Con(300m, activos: false)); // el inactivo conserva su valor
        Assert.Equal(2, Con(350m));
    }

    // CA2 [borde] T-HU02b-2 (decidido 18/12): se actualizan la ficha y las cuotas PENDIENTES del mes elegido; otros meses y las pagadas no cambian.
    [Fact]
    public async Task HU02b_Confirma_CuotaPendienteDelMesSube_PagadaYOtroMesNoCambian()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-04-01" });
        RupiFactory.Escalar<int>("UPDATE monthly_fees SET status='pagada' WHERE id=(SELECT min(id) FROM monthly_fees WHERE period='2027-03-01') RETURNING id");
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(5, j.GetProperty("actualizados").GetInt32());
        Assert.Equal(4, j.GetProperty("cuotasActualizadas").GetInt32());
        Assert.Contains("4 cuotas", j.GetProperty("mensaje").GetString());
        Assert.Equal(4, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE period='2027-03-01' AND amount=310 AND status='pendiente'"));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE period='2027-03-01' AND amount=300 AND status='pagada'"));
        Assert.Equal(5, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE period='2027-04-01' AND amount=300"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE period='2027-04-01' AND amount=310"));
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE amount=350 AND period='2027-03-01'"));
    }

    // Regla del jefe (19/12): solo cambian las cuotas pendientes del mes que tienen el importe ACTUAL; una con otro importe (editada o generada antes de un cambio de la ficha) no se toca.
    [Fact]
    public async Task HU02b_CuotaPendienteDelMesConOtroImporte_NoCambia_YElPreviewNoLaCuenta()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        var distinta = RupiFactory.Escalar<int>("UPDATE monthly_fees SET amount=305 WHERE id=(SELECT min(id) FROM monthly_fees WHERE period='2027-03-01' AND amount=300) RETURNING id");
        var vista = await Json(await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300&period=2027-03-01"));
        Assert.Equal(4, vista.GetProperty("cuotasPendientes").GetInt32()); // 5 cuotas de 300 menos la que tiene 305
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(4, (await Json(r)).GetProperty("cuotasActualizadas").GetInt32());
        Assert.Equal(305m, RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE id={distinta}"));
        Assert.Equal(4, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE period='2027-03-01' AND amount=310"));
        Assert.Equal(5, Con(310m)); // la ficha sí cambia para los 5 residentes
    }

    // Un mes sin cuotas generadas: solo cambia la ficha y el cartel dice que no hubo cuotas.
    [Fact]
    public async Task HU02b_MesSinCuotasGeneradas_SoloCambiaLaFicha()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(period: "2027-06-15"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(0, (await Json(r)).GetProperty("cuotasActualizadas").GetInt32());
        Assert.Equal(5, Con(310m));
    }

    // Cuota con cobranza aplicada: si el valor nuevo queda por debajo de lo aplicado se rechaza todo (409, nada cambia).
    [Fact]
    public async Task HU02b_CuotaConAplicadoMayorAlNuevoValor_409_SinCambiarNada()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        var cuota = RupiFactory.Escalar<int>("SELECT min(id) FROM monthly_fees WHERE period='2027-03-01' AND amount=300");
        var mov = Movimiento(290m);
        RupiFactory.Escalar<int>($"INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES ({mov},{cuota},290) RETURNING id");
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(nuevo: 280m));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("cobranza aplicada", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(5, Con(300m));
        Assert.Equal(5, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE period='2027-03-01' AND amount=300"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='monthly_fees' AND action='modificar'"));
    }

    // Si el valor nuevo es justo lo aplicado, la cuota queda saldada ('pagada').
    [Fact]
    public async Task HU02b_NuevoValorIgualAlAplicado_LaCuotaPasaAPagada()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        var cuota = RupiFactory.Escalar<int>("SELECT min(id) FROM monthly_fees WHERE period='2027-03-01' AND amount=300");
        var mov = Movimiento(280m);
        RupiFactory.Escalar<int>($"INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES ({mov},{cuota},280) RETURNING id");
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(nuevo: 280m));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("pagada", RupiFactory.Escalar<string>($"SELECT status FROM monthly_fees WHERE id={cuota}"));
        Assert.Equal(280m, RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE id={cuota}"));
    }

    // Auditoría: una fila por cuota cambiada, con antes y después.
    [Fact]
    public async Task HU02b_CuotasCambiadas_DejanUnRegistroCadaUnaConAntesYDespues()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido());
        Assert.Equal(5, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='monthly_fees' AND action='modificar'"));
        var d = RupiFactory.Escalar<string>("SELECT detail::text FROM audit_log WHERE table_name='monthly_fees' AND action='modificar' ORDER BY id LIMIT 1");
        Assert.Contains("300", d);
        Assert.Contains("310", d);
    }

    // El período es obligatorio y válido.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("marzo")]
    [InlineData("1999-12-01")]
    [InlineData("2101-01-01")]
    public async Task HU02b_PeriodoFaltanteOInvalido_400_SinTocarNada(string? periodo)
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", new { currentAmount = 300m, newAmount = 310m, expectedIds = Ids(300m), period = periodo });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("period", (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(5, Con(300m));
    }

    // La vista previa informa cuántas cuotas pendientes del mes se actualizarían.
    [Fact]
    public async Task HU02b_ListadoPrevio_ConPeriodo_InformaCuantasCuotasPendientesSeActualizan()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        RupiFactory.Escalar<int>("UPDATE monthly_fees SET status='pagada' WHERE id=(SELECT min(id) FROM monthly_fees WHERE amount=300) RETURNING id");
        var j = await Json(await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300&period=2027-03-01"));
        Assert.Equal(4, j.GetProperty("cuotasPendientes").GetInt32());
        var mal = await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300&period=xx");
        Assert.Equal(HttpStatusCode.BadRequest, mal.StatusCode);
    }

    // CA3 [error] T-HU02b-3: un valor nuevo menor o igual a cero (o inválido) se rechaza y no cambia nada.
    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10000000000")]
    [InlineData("310.555")]
    public async Task HU02b_Intenta_ValorInvalidoMenorIgual_Rechaza(string nuevo)
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(nuevo: decimal.Parse(nuevo, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("newAmount", (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(5, Con(300m));
    }

    [Fact]
    public async Task HU02b_ValorNuevoIgualAlActual_400_YFaltaElValorActual_400()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(nuevo: 300m))).StatusCode);
        var sinActual = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", new { newAmount = 310m, expectedIds = Ids(300m), period = "2027-03-01" });
        Assert.Equal(HttpStatusCode.BadRequest, sinActual.StatusCode);
        Assert.Equal("currentAmount", (await Json(sinActual)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(5, Con(300m));
    }

    // Confirmación previa: sin la cantidad que se vio en el listado no se actualiza; si la lista cambió, tampoco.
    [Fact]
    public async Task HU02b_SinConfirmarLaCantidad_400_YSiLaListaCambio_409_SinTocarNada()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var sin = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", new { currentAmount = 300m, newAmount = 310m, period = "2027-03-01" });
        Assert.Equal(HttpStatusCode.BadRequest, sin.StatusCode);
        Assert.Equal("expectedIds", (await Json(sin)).GetProperty("errores")[0].GetProperty("campo").GetString());
        var cambio = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(ids: Ids(300m).Take(4).ToArray()));
        Assert.Equal(HttpStatusCode.Conflict, cambio.StatusCode);
        Assert.Contains("cambió", (await Json(cambio)).GetProperty("mensaje").GetString());
        Assert.Equal(5, Con(300m));
    }

    // Confirmación por identidad: misma cantidad pero otro residente => 409 y no se toca nada.
    [Fact]
    public async Task HU02b_MismaCantidadOtroResidente_409_SinTocarNada()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var vistos = Ids(300m);
        // Entre el listado y la confirmación un residente se da de baja y entra otro con la misma cuota: la cantidad sigue siendo 5.
        RupiFactory.Escalar<int>($"UPDATE residents SET is_active=false WHERE id={vistos[0]} RETURNING id");
        var nuevo = Residente(300m);
        Assert.Equal(5, Ids(300m).Length);
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(ids: vistos));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("cambió", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(5, Con(300m));
        Assert.Equal(0, Con(310m));
        Assert.Contains(nuevo, Ids(300m));
    }

    // El listado previo informa todos los ids del conjunto aunque la lista esté paginada.
    [Fact]
    public async Task HU02b_ListadoPrevio_DevuelveTodosLosIdsAunPaginado()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var j = await Json(await admin.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300&pagina=1&tamano=2"));
        Assert.Equal(2, j.GetProperty("items").GetArrayLength());
        Assert.Equal(Ids(300m), j.GetProperty("ids").EnumerateArray().Select(x => x.GetInt32()).ToArray());
    }

    [Fact]
    public async Task HU02b_NingunResidenteConEseValor_409()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var r = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(actual: 999m, ids: Array.Empty<int>()));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("No hay residentes activos", (await Json(r)).GetProperty("mensaje").GetString());
    }

    // CA5 [normal] T-HU02b-5: cartel con la acción y un registro en el historial por residente, con el antes y el después.
    [Fact]
    public async Task HU02b_Completa_Actualizacion_EscribeUnRegistroPorResidenteConAntesYDespues()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido());
        Assert.Equal(5, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='residents' AND action='modificar'"));
        var detalle = RupiFactory.Escalar<string>("SELECT detail::text FROM audit_log WHERE table_name='residents' AND action='modificar' ORDER BY id LIMIT 1");
        Assert.Contains("300", detalle);
        Assert.Contains("310", detalle);
        Assert.Contains("lote", detalle);
        Assert.Equal(5, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='residents' AND business_unit_id IS NOT NULL"));
    }

    [Fact]
    public async Task HU02b_DosActualizacionesSimultaneas_UnaAplicaYLaOtraRecibe409()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var rs = await Task.WhenAll(admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(nuevo: 310m)), admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(nuevo: 320m)));
        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, Con(300m));
        Assert.Equal(5, Con(310m) + Con(320m));
    }

    [Fact]
    public async Task HU02b_ConSoloPermisoVer_ListaPeroNoActualiza_SinPermisoDa403_SinSesionDa401()
    {
        var admin = await Admin();
        DatosDeLaSpec();
        var id = await _f.CrearUsuario(admin, "lector_bloque", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "cuotas", true, false);
        var ver = await _f.ClienteConSesion("lector_bloque", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await ver.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido())).StatusCode);
        Assert.Equal(5, Con(300m));
        await _f.Permisos(admin, id, "cuotas", false, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/residents/fee-bulk-update/preview?currentAmount=300")).StatusCode);
    }

    // Plural (tester 19/12): con un solo residente y una sola cuota el cartel dice «1 residente» y «1 cuota pendiente», y el rechazo «1 cuota ... tiene».
    [Fact]
    public async Task HU02b_UnSoloResidenteYUnaCuota_ElMensajeVaEnSingular()
    {
        var admin = await Admin();
        Residente(400m);
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        var cuota = RupiFactory.Escalar<int>("SELECT min(id) FROM monthly_fees WHERE period='2027-03-01' AND amount=400");
        var baja = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(actual: 400m, nuevo: 380m));
        Assert.Equal(HttpStatusCode.OK, baja.StatusCode); // sin cobranza aplicada todavía: la cuota baja a 380
        var mov = Movimiento(390m);
        RupiFactory.Escalar<int>($"INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES ({mov},{cuota},370) RETURNING id");
        var r409 = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(actual: 380m, nuevo: 360m));
        Assert.Equal(HttpStatusCode.Conflict, r409.StatusCode);
        var m409 = (await Json(r409)).GetProperty("mensaje").GetString()!;
        Assert.Contains("1 cuota de 03/2027 tiene cobranza aplicada", m409);
        Assert.DoesNotContain("(s)", m409);
        var ok = await admin.PostAsJsonAsync("/api/residents/fee-bulk-update", Pedido(actual: 380m, nuevo: 390m));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var m = (await Json(ok)).GetProperty("mensaje").GetString()!;
        Assert.Contains("de 1 residente de $", m);
        Assert.Contains("y 1 cuota pendiente de 03/2027", m);
        Assert.DoesNotContain("1 residentes", m);
        Assert.DoesNotContain("1 cuotas", m);
    }
}
