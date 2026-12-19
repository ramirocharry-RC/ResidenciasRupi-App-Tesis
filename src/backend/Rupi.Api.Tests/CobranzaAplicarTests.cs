using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07b2 (aplicar cobranza a cuotas): POST /api/collections/{id}/apply. El importe de la cobranza se reparte entre cuotas pendientes del mismo residente;
/// de cada cuota se aplica como mucho su saldo y lo que sobra de la cobranza queda sin aplicar (a favor del residente), con aviso. Módulo cuotas, permiso modificar.
/// Datos inventados: cobranza 200,00 sobre cuota 300,00 (spec).</summary>
public class CobranzaAplicarTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _cobro, _egreso, _moneda, _residente, _otro;
    private int _periodo;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public CobranzaAplicarTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo aplicar','residencia',true) RETURNING id");
        var ingresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos demo',false,true,true) RETURNING id");
        var egresos = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos demo',false,true,false) RETURNING id");
        _cobro = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ingresos},'Cobro en efectivo',true,true) RETURNING id");
        _egreso = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({egresos},'Pago de servicio',true,true) RETURNING id");
        _moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        _residente = Residente("Ana");
        _otro = Residente("Beto");
    }

    public void Dispose() => _f.Dispose();

    private int Residente(string nombre) => RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('{nombre}','Aplicar',300,true) RETURNING id");
    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string Importe(decimal v) => v.ToString(Inv);

    /// <summary>Una cuota pendiente del residente por el importe dado (un mes distinto cada vez).</summary>
    private int Cuota(decimal importe, int? residente = null, string estado = "pendiente")
    {
        var mes = ++_periodo;
        var anio = 2027 + (mes - 1) / 12;
        var m = (mes - 1) % 12 + 1;
        return RupiFactory.Escalar<int>(
            $"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({residente ?? _residente},'{anio}-{m:00}-01','{anio}-{m:00}-10','Cuota de prueba {mes}','cuota',{Importe(importe)},'{estado}') RETURNING id");
    }

    /// <summary>Registra una cobranza (HU07b1) del residente y devuelve el id del movimiento.</summary>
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

    private static object Pedido(params (int cuota, decimal importe)[] l) => new { applications = l.Select(x => new { monthlyFeeId = x.cuota, amount = x.importe }).ToArray() };
    private static string Ruta(int mov) => $"/api/collections/{mov}/apply";
    private static string Estado(int cuota) => RupiFactory.Escalar<string>($"SELECT status FROM monthly_fees WHERE id={cuota}");
    private static decimal Aplicado(int cuota) => RupiFactory.Escalar<decimal>($"SELECT coalesce(sum(applied_amount),0) FROM payment_applications WHERE monthly_fee_id={cuota}");
    private static int Aplicaciones() => RupiFactory.Escalar<int>("SELECT count(*) FROM payment_applications");

    // CA1 [normal] T-HU07b2-1: la cobranza de 200 se aplica a la cuota de 300; el saldo baja a 100 y la cuota sigue pendiente.
    [Fact]
    public async Task HU07b2_AplicaCuotasSaldo_Cobranza_SaldoBaja()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 200m)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(200m, j.GetProperty("aplicado").GetDecimal());
        Assert.Equal(0m, j.GetProperty("sinAplicar").GetDecimal());
        var d = j.GetProperty("detalle")[0];
        Assert.Equal(cuota, d.GetProperty("monthlyFeeId").GetInt32());
        Assert.Equal(200m, d.GetProperty("aplicado").GetDecimal());
        Assert.Equal(100m, d.GetProperty("saldoRestante").GetDecimal());
        Assert.Equal("pendiente", d.GetProperty("estado").GetString());
        Assert.Equal(200m, Aplicado(cuota));
        Assert.Equal("pendiente", Estado(cuota));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM payment_applications WHERE cash_movement_id={mov} AND monthly_fee_id={cuota} AND applied_amount=200"));
    }

    [Fact]
    public async Task HU07b2_Aplica_ElSaldoCompleto_LaCuotaPasaAPagada()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var r = await admin.PostAsJsonAsync(Ruta(await Cobranza(300m)), Pedido((cuota, 300m)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("pagada", (await Json(r)).GetProperty("detalle")[0].GetProperty("estado").GetString());
        Assert.Equal("pagada", Estado(cuota));
    }

    [Fact]
    public async Task HU07b2_Aplica_DosCobranzasALaMismaCuota_SumanYAlLlegarAlSaldoQuedaPagada()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(await Cobranza(200m)), Pedido((cuota, 200m)))).StatusCode);
        Assert.Equal("pendiente", Estado(cuota));
        var segunda = await admin.PostAsJsonAsync(Ruta(await Cobranza(100m)), Pedido((cuota, 100m)));
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Equal("pagada", Estado(cuota));
        Assert.Equal(300m, Aplicado(cuota));
    }

    // CA2 [borde] T-HU07b2-2: el importe pedido es mayor que el saldo; se aplica solo el saldo, el excedente queda sin aplicar y se avisa.
    [Fact]
    public async Task HU07b2_Aplica_ImporteMayorSaldo_ExcedenteQuedaComoCredito()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(500m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 500m)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(300m, j.GetProperty("aplicado").GetDecimal());
        Assert.Equal(200m, j.GetProperty("sinAplicar").GetDecimal());
        Assert.False(string.IsNullOrWhiteSpace(j.GetProperty("aviso").GetString()));
        Assert.Contains("200,00", j.GetProperty("mensaje").GetString());
        Assert.Equal(300m, Aplicado(cuota));
        Assert.Equal("pagada", Estado(cuota));
    }

    // Una sola cifra de «sin aplicar» (tester, 19/12): el aviso de recorte no lleva monto y «sin aplicar» es solo lo que queda de la cobranza.
    [Fact]
    public async Task HU07b2_Aplica_ImporteMayorSaldo_ElAvisoNoLlevaMontoYSinAplicarEsLoQueQuedaDeLaCobranza()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(500m);
        var j = await Json(await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 450m)))); // se pide 450 con saldo 300: el aviso no debe decir 150
        var aviso = j.GetProperty("aviso").GetString()!;
        Assert.Contains("solo el saldo de la cuota", aviso);
        Assert.DoesNotMatch(@"\d", aviso);
        Assert.Equal(200m, j.GetProperty("sinAplicar").GetDecimal()); // 500 - 300 aplicados
        var mensaje = j.GetProperty("mensaje").GetString()!;
        Assert.Contains("Quedan $ 200,00 sin aplicar", mensaje);
        Assert.DoesNotContain("150,00", mensaje);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(mensaje, "sin aplicar"));
    }

    // Dos cuotas en el mismo pedido, una se pasa de su saldo: se aplica el saldo de esa y lo pedido de la otra.
    [Fact]
    public async Task HU07b2_Aplica_DosCuotasUnaSePasaDeSuSaldo_AplicaSoloSuSaldoYAvisa()
    {
        var admin = await Admin();
        var chica = Cuota(100m);
        var grande = Cuota(300m);
        var mov = await Cobranza(400m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((chica, 250m), (grande, 150m)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(250m, j.GetProperty("aplicado").GetDecimal());
        Assert.Equal(150m, j.GetProperty("sinAplicar").GetDecimal());
        Assert.False(string.IsNullOrWhiteSpace(j.GetProperty("aviso").GetString()));
        Assert.Equal(100m, Aplicado(chica));
        Assert.Equal("pagada", Estado(chica));
        Assert.Equal(150m, Aplicado(grande));
        Assert.Equal("pendiente", Estado(grande));
        var detalle = j.GetProperty("detalle").EnumerateArray().ToDictionary(x => x.GetProperty("monthlyFeeId").GetInt32(), x => x.GetProperty("aplicado").GetDecimal());
        Assert.Equal(100m, detalle[chica]);
        Assert.Equal(150m, detalle[grande]);
    }

    [Fact]
    public async Task HU07b2_Aplica_LoQueSobraDeLaCobranza_SeAvisaAunqueNingunaCuotaSePase()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var r = await admin.PostAsJsonAsync(Ruta(await Cobranza(200m)), Pedido((cuota, 120m)));
        var j = await Json(r);
        Assert.Equal(120m, j.GetProperty("aplicado").GetDecimal());
        Assert.Equal(80m, j.GetProperty("sinAplicar").GetDecimal());
        Assert.Contains("80,00", j.GetProperty("mensaje").GetString());
    }

    // CA3 [error] T-HU07b2-3: una cuota ya pagada no recibe aplicaciones y el pedido entero se rechaza sin tocar nada.
    [Fact]
    public async Task HU07b2_IntentaAplicar_CuotaYaPagada_Rechaza()
    {
        var admin = await Admin();
        var pagada = Cuota(300m, estado: "pagada");
        var pendiente = Cuota(300m);
        var mov = await Cobranza(400m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((pendiente, 100m), (pagada, 100m)));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("pagada", (await Json(r)).GetProperty("mensaje").GetString()!.ToLowerInvariant());
        Assert.Equal(0, Aplicaciones());
        Assert.Equal(0m, Aplicado(pendiente));
    }

    // Regla única (jefe, 19/12): se compara lo APLICABLE (suma de min(importe, saldo de cada cuota)) con lo que queda de la cobranza, no lo tipeado.
    [Fact]
    public async Task HU07b2_Aplica_PedidoMayorPeroLoAplicableCabe_AplicaSoloLoAplicable()
    {
        var admin = await Admin();
        var a = Cuota(40m);
        var b = Cuota(50m);
        var mov = await Cobranza(100m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((a, 80m), (b, 80m))); // se pide 160, pero solo es aplicable 90
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(90m, j.GetProperty("aplicado").GetDecimal());
        Assert.Equal(10m, j.GetProperty("sinAplicar").GetDecimal());
        Assert.Equal(40m, Aplicado(a));
        Assert.Equal(50m, Aplicado(b));
    }

    [Fact]
    public async Task HU07b2_Aplica_LoAplicableSuperaLoQueQueda_409_ConLoAplicableEnElMensaje()
    {
        var admin = await Admin();
        var a = Cuota(80m);
        var b = Cuota(50m);
        var mov = await Cobranza(100m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((a, 80m), (b, 90m))); // aplicable: 80 + 50 = 130 > 100
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        var m = (await Json(r)).GetProperty("mensaje").GetString();
        Assert.Contains("130,00", m);
        Assert.Contains("100,00", m);
        Assert.Equal(0, Aplicaciones());
    }

    [Fact]
    public async Task HU07b2_Aplica_SumaMayorAlImporteDeLaCobranza_409_YCuentaLoYaAplicado()
    {
        var admin = await Admin();
        var a = Cuota(300m);
        var b = Cuota(300m);
        var mov = await Cobranza(200m);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((a, 120m), (b, 120m)))).StatusCode);
        Assert.Equal(0, Aplicaciones());
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((a, 150m)))).StatusCode);
        // Quedan 50 de la cobranza: pedir 60 a otra cuota supera lo que queda.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((b, 60m)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((b, 50m)))).StatusCode);
        Assert.Equal(2, Aplicaciones());
        // Totalmente aplicada: no admite más.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((Cuota(300m), 10m)))).StatusCode);
    }

    [Fact]
    public async Task HU07b2_Aplica_MismaCobranzaALaMismaCuotaDeNuevo_409()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 50m)))).StatusCode);
        var otra = await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 50m)));
        Assert.Equal(HttpStatusCode.Conflict, otra.StatusCode);
        Assert.Equal(50m, Aplicado(cuota));
    }

    [Fact]
    public async Task HU07b2_Aplica_CuotaDeOtroResidenteOInexistente_400_SinTocarNada()
    {
        var admin = await Admin();
        var ajena = Cuota(300m, residente: _otro);
        var propia = Cuota(300m);
        var mov = await Cobranza(400m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((propia, 100m), (ajena, 100m)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((99999, 100m)))).StatusCode);
        Assert.Equal(0, Aplicaciones());
    }

    [Fact]
    public async Task HU07b2_Aplica_PedidoInvalido_400()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), new { applications = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 0m)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, -5m)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 10.555m)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 10000000000m)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((0, 10m)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 10m), (cuota, 20m)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Ruta(mov), new { applications = new[] { new { monthlyFeeId = cuota, amount = "mucho" } } })).StatusCode);
        Assert.Equal(0, Aplicaciones());
    }

    [Fact]
    public async Task HU07b2_Aplica_CobranzaAnuladaInexistenteOQueNoEsDeUnResidente_RechazaSinTocarNada()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var anulada = await Cobranza(200m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{anulada}/void", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Ruta(anulada), Pedido((cuota, 100m)))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync(Ruta(99999), Pedido((cuota, 100m)))).StatusCode);
        // Un ingreso de caja sin residente y un egreso no se aplican a cuotas.
        var sinResidente = await admin.PostAsJsonAsync("/api/cash-movements", new
        { businessUnitId = _unidad, cashOperationId = _cobro, currencyId = _moneda, movementDate = "2026-12-10", amount = 100m, receiptNumber = "9", observations = "Ingreso suelto" });
        Assert.Equal(HttpStatusCode.Created, sinResidente.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Ruta((await Json(sinResidente)).GetProperty("id").GetInt32()), Pedido((cuota, 50m)))).StatusCode);
        var egreso = await admin.PostAsJsonAsync("/api/cash-movements", new
        { businessUnitId = _unidad, cashOperationId = _egreso, currencyId = _moneda, movementDate = "2026-12-10", amount = 100m, receiptNumber = "10", observations = "Egreso" });
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Ruta((await Json(egreso)).GetProperty("id").GetInt32()), Pedido((cuota, 50m)))).StatusCode);
        Assert.Equal(0, Aplicaciones());
    }

    // La aplicación no inventa asientos: la cuenta corriente conserva los de la cobranza.
    [Fact]
    public async Task HU07b2_Aplica_NoCreaNiCambiaAsientosDeLaCuentaCorriente()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        var antes = RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries");
        await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 200m)));
        Assert.Equal(antes, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries"));
        Assert.Equal(200m, RupiFactory.Escalar<decimal>($"SELECT amount FROM resident_account_entries WHERE cash_movement_id={mov}"));
    }

    // CA4 [normal] T-HU07b2-4: cartel con la acción y una fila del historial con usuario, fecha y detalle por cuota.
    [Fact]
    public async Task HU07b2_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        var r = await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 200m)));
        var mensaje = (await Json(r)).GetProperty("mensaje").GetString()!;
        Assert.Contains("200,00", mensaje);
        Assert.Contains("1 cuota", mensaje);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='payment_applications' AND action='crear'"));
        var detalle = RupiFactory.Escalar<string>("SELECT detail FROM audit_log WHERE table_name='payment_applications' AND action='crear'").Replace(" ", "");
        Assert.Contains($"\"cashMovementId\":{mov}", detalle);
        Assert.Contains($"\"monthlyFeeId\":{cuota}", detalle);
        Assert.Equal(_unidad, RupiFactory.Escalar<int>("SELECT business_unit_id FROM audit_log WHERE table_name='payment_applications'"));
    }

    [Fact]
    public async Task HU07b2_Aplica_ConPermisoCuotasModificar_SiNoCaja_NiSoloVer()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(400m);
        async Task<HttpClient> Con(string u, string modulo, bool ver, bool mod)
        {
            var id = await _f.CrearUsuario(admin, u, "ClaveDePrueba-2026");
            await _f.Permisos(admin, id, modulo, ver, mod);
            return await _f.ClienteConSesion(u, "ClaveDePrueba-2026");
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("solo_ver_c", "cuotas", true, false)).PostAsJsonAsync(Ruta(mov), Pedido((cuota, 100m)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("solo_caja_c", "caja", true, true)).PostAsJsonAsync(Ruta(mov), Pedido((cuota, 100m)))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PostAsJsonAsync(Ruta(mov), Pedido((cuota, 100m)))).StatusCode);
        Assert.Equal(0, Aplicaciones());
        Assert.Equal(HttpStatusCode.OK, (await (await Con("aplica_c", "cuotas", true, true)).PostAsJsonAsync(Ruta(mov), Pedido((cuota, 100m)))).StatusCode);
    }

    // Dos pedidos simultáneos que juntos superan la cobranza: uno se aplica y el otro recibe 409.
    [Fact]
    public async Task HU07b2_Aplica_DosPedidosSimultaneosQueSuperanLaCobranza_UnoAplicaYElOtro409()
    {
        var admin = await Admin();
        var a = Cuota(300m);
        var b = Cuota(300m);
        var mov = await Cobranza(200m);
        var rs = await Task.WhenAll(admin.PostAsJsonAsync(Ruta(mov), Pedido((a, 150m))), admin.PostAsJsonAsync(Ruta(mov), Pedido((b, 150m))));
        Assert.Equal(1, rs.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, rs.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(150m, RupiFactory.Escalar<decimal>($"SELECT coalesce(sum(applied_amount),0) FROM payment_applications WHERE cash_movement_id={mov}"));
    }

    // Anular desde caja una cobranza con importes aplicados: 409 (hasta que exista «deshacer aplicación»).
    [Fact]
    public async Task HU07b2_AnulaDesdeCaja_CobranzaConAplicaciones_409YSinAplicaciones_Anula()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 50m)));
        var r = await admin.PostAsync($"/api/cash-movements/{mov}/void", null);
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("La cobranza tiene importes aplicados a cuotas: no se puede anular", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.False(RupiFactory.Escalar<bool>($"SELECT is_voided FROM cash_movements WHERE id={mov}"));
        var libre = await Cobranza(100m);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/cash-movements/{libre}/void", null)).StatusCode);
    }

    // Editar desde caja una cobranza con aplicaciones: el importe no puede quedar por debajo de lo aplicado; lo demás se puede editar.
    [Fact]
    public async Task HU07b2_EditaDesdeCaja_ImporteMenorQueLoAplicado_409_ElRestoSePuedeEditar()
    {
        var admin = await Admin();
        var cuota = Cuota(300m);
        var mov = await Cobranza(200m);
        await admin.PostAsJsonAsync(Ruta(mov), Pedido((cuota, 150m)));
        object Edicion(decimal importe, string planilla = "15", string fecha = "2026-12-10") => new
        { businessUnitId = _unidad, cashOperationId = _cobro, currencyId = _moneda, movementDate = fecha, amount = importe, receiptNumber = planilla, observations = "Edición de prueba" };

        var menor = await admin.PutAsJsonAsync($"/api/cash-movements/{mov}", Edicion(100m));
        Assert.Equal(HttpStatusCode.Conflict, menor.StatusCode);
        Assert.Contains("aplicado", (await Json(menor)).GetProperty("mensaje").GetString());
        Assert.Equal(200m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={mov}"));
        Assert.Equal(200m, RupiFactory.Escalar<decimal>($"SELECT amount FROM resident_account_entries WHERE cash_movement_id={mov}"));
        // Igual a lo aplicado, mayor o solo otros datos: se puede.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/cash-movements/{mov}", Edicion(150m))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/cash-movements/{mov}", Edicion(180m, planilla: "16", fecha: "2026-12-11"))).StatusCode);
        Assert.Equal("16", RupiFactory.Escalar<string>($"SELECT receipt_number FROM cash_movements WHERE id={mov}"));
    }

    // La base: una aplicación con importe cero o negativo no entra, y una cobranza no se repite sobre la misma cuota.
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void HU07b2_BaseDeDatos_AplicacionConImporteCeroONegativo_Rechaza(string importe)
    {
        var cuota = Cuota(300m);
        var mov = RupiFactory.Escalar<int>($"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided) VALUES ({_unidad},{_cobro},{_moneda},'2026-12-10','efectivo',100,false) RETURNING id");
        Assert.ThrowsAny<Exception>(() => RupiFactory.Escalar<int>($"INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES ({mov},{cuota},{importe}) RETURNING id"));
    }
}
