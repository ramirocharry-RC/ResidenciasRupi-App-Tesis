using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU15 (descuentos e intereses a mano, CU20): POST /api/residents/{id}/entries. Un interés es un cargo y un descuento un pago en la cuenta corriente (ADR-012: el
/// saldo se deriva, sin asiento ligado a una cuota). Módulo cuotas, permiso modificar. Datos inventados: cuota 300,00 y descuento 30,00 = saldo 270,00 (spec).</summary>
public class AjustesCuentaTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _residente, _otro;

    public AjustesCuentaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _residente = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Ajuste',300,true) RETURNING id");
        _otro = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Beto','Ajuste',300,true) RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string Ruta(int id) => $"/api/residents/{id}/entries";
    private int Cuota(decimal importe, string estado = "pendiente", int mes = 3) => RupiFactory.Escalar<int>(
        $"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({_residente},'2027-{mes:00}-01','2027-{mes:00}-10','Cuota 2027-{mes:00}','cuota',{importe.ToString(System.Globalization.CultureInfo.InvariantCulture)},'{estado}') RETURNING id");
    private async Task<decimal> Saldo(int residente) => (await Json(await (await Admin()).GetAsync($"/api/residents/{residente}/account"))).GetProperty("balance").GetDecimal();
    private static object Pedido(string tipo = "descuento", object? importe = null, string? concepto = "Descuento cuota marzo", string? fecha = "2027-03-05") =>
        new { kind = tipo, amount = importe ?? 30m, concept = concepto, date = fecha };

    // CA1 [normal] T-HU15-1: un descuento baja el saldo y un interés lo sube; queda registrado quién y cuándo (historial).
    [Fact]
    public async Task HU15_CargaMano_DescuentoInteres_AjustaCuentaCorrienteQueda()
    {
        Cuota(300m);
        var admin = await Admin();
        var d = await admin.PostAsJsonAsync(Ruta(_residente), Pedido("descuento", 30m));
        Assert.Equal(HttpStatusCode.Created, d.StatusCode);
        var jd = await Json(d);
        Assert.Contains("descuento", jd.GetProperty("mensaje").GetString());
        Assert.Contains("30,00", jd.GetProperty("mensaje").GetString());
        Assert.Equal(270m, await Saldo(_residente));
        var i = await admin.PostAsJsonAsync(Ruta(_residente), Pedido("interes", 12.5m, "Interés por mora marzo"));
        Assert.Equal(HttpStatusCode.Created, i.StatusCode);
        Assert.Equal(282.5m, await Saldo(_residente));
        var id = jd.GetProperty("id").GetInt32();
        Assert.Equal("pago", RupiFactory.Escalar<string>($"SELECT entry_type FROM resident_account_entries WHERE id={id}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='resident_account_entries' AND record_id={id} AND action='crear' AND user_id IS NOT NULL"));
        var detalle = RupiFactory.Escalar<string>($"SELECT detail FROM audit_log WHERE table_name='resident_account_entries' AND record_id={id}");
        Assert.Contains("descuento", detalle);
        Assert.Contains("30", detalle);
        // En la cuenta se ve con su concepto.
        var cuenta = await Json(await admin.GetAsync($"/api/residents/{_residente}/account"));
        Assert.Contains(cuenta.GetProperty("items").EnumerateArray(), m => m.GetProperty("concept").GetString() == "Descuento cuota marzo" && m.GetProperty("kind").GetString() == "pago");
    }

    // CA2 [error] T-HU15-2: importe vacío (y los demás datos que faltan o sobran) se rechaza sin guardar nada.
    [Fact]
    public async Task HU15_Guarda_ImporteVacio_Rechaza()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), new { kind = "interes", concept = "Interés" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(((await Json(r)).GetProperty("errores")).EnumerateArray(), e => e.GetProperty("campo").GetString() == "amount" && e.GetProperty("mensaje").GetString() == "El importe es obligatorio");
        foreach (var malo in new object[] { 0m, -5m, 1.234m, 100000000000m })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("interes", malo))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("otra", 10m))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("interes", 10m, concepto: "  "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("interes", 10m, concepto: new string('x', 81)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("interes", 10m, fecha: "1999-01-01"))).StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='resident_account_entries'"));
    }

    // CA3 [borde] T-HU15-3: un interés sobre una cuota ya pagada se acepta como cargo aparte (la cuota no cambia).
    [Fact]
    public async Task HU15_Carga_InteresSobreCuotaPagada_AceptaComoCargoAparte()
    {
        var cuota = Cuota(300m, "pagada");
        var r = await (await Admin()).PostAsJsonAsync(Ruta(_residente), Pedido("interes", 20m, "Interés por pago tardío"));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal("pagada", RupiFactory.Escalar<string>($"SELECT status FROM monthly_fees WHERE id={cuota}"));
        Assert.Equal(300m, RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE id={cuota}"));
        // El asiento es un cargo sin cuota (ADR-012: nunca un cargo ligado a una cuota).
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries WHERE entry_type='cargo' AND monthly_fee_id IS NULL AND amount=20"));
        Assert.Equal(320m, await Saldo(_residente));
    }

    // CA4 [normal] T-HU15-4: el cartel dice la acción realizada (con el nombre y el importe) y el historial guarda usuario, fecha y detalle.
    [Fact]
    public async Task HU15_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var r = await (await Admin()).PostAsJsonAsync(Ruta(_residente), Pedido("interes", 1234.5m, "Interés"));
        Assert.Equal("Se registró el interés de $ 1.234,50 en la cuenta de Ana Ajuste", (await Json(r)).GetProperty("mensaje").GetString());
    }

    // Reglas del servidor: sin fecha vale hoy; un descuento no deja saldo a favor; el residente debe existir; un residente dado de baja también puede tener ajustes.
    [Fact]
    public async Task HU15_Carga_SinFecha_UsaHoy_Y_ResidenteDeBajaYInexistente()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), new { kind = "interes", amount = 5m, concept = "Interés" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await Json(r)).GetProperty("id").GetInt32();
        Assert.Equal(Rupi.Api.Servicios.ReservaService.Hoy(), DateOnly.FromDateTime(RupiFactory.Escalar<DateTime>($"SELECT entry_date::timestamp FROM resident_account_entries WHERE id={id}")));
        RupiFactory.Escalar<int>($"UPDATE residents SET is_active=false WHERE id={_residente} RETURNING id");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("interes", 5m))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync(Ruta(999999), Pedido("interes", 5m))).StatusCode);
    }

    [Fact]
    public async Task HU15_Carga_DescuentoMayorQueLaDeuda_Rechaza()
    {
        Cuota(300m);
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync(Ruta(_residente), Pedido("descuento", 300.01m));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("El descuento no puede superar lo que debe el residente ($ 300,00)", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync(Ruta(_residente), Pedido("descuento", 300m))).StatusCode);
        Assert.Equal(0m, await Saldo(_residente));
        // Otro residente sin deuda: ningún descuento.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(_otro), Pedido("descuento", 1m))).StatusCode);
    }

    [Fact]
    public async Task HU15_Carga_UsuarioSinPermisoModificar_Rechaza()
    {
        var admin = await Admin();
        async Task<HttpClient> Con(string u, string modulo, bool ver, bool mod)
        {
            var id = await _f.CrearUsuario(admin, u, "ClaveDePrueba-2026");
            await _f.Permisos(admin, id, modulo, ver, mod);
            return await _f.ClienteConSesion(u, "ClaveDePrueba-2026");
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("aj_ver", "cuotas", true, false)).PostAsJsonAsync(Ruta(_residente), Pedido("interes", 5m))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("aj_caja", "caja", true, true)).PostAsJsonAsync(Ruta(_residente), Pedido("interes", 5m))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PostAsJsonAsync(Ruta(_residente), Pedido("interes", 5m))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await (await Con("aj_mod", "cuotas", true, true)).PostAsJsonAsync(Ruta(_residente), Pedido("interes", 5m))).StatusCode);
    }
}
