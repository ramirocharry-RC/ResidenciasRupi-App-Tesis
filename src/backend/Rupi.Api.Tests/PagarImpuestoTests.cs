using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU09c (registrar el pago de un impuesto o servicio): POST /api/charges/{id}/pay. El pago crea el egreso de caja por el total pagado y cierra el cargo
/// (cash_movement_id, paid_amount, paid_date) en una sola transacción; la unidad de gestión viene del servicio pero se puede cambiar y es obligatoria; no hay pago
/// parcial; el excedente es interés y queda en el propio cargo (paid_amount − amount), no en la cuenta de ningún residente. Un movimiento que pagó un cargo no se anula
/// ni cambia de importe. Datos inventados: pago 130,00 sobre 120,00 (interés 10,00).</summary>
public class PagarImpuestoTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _otra, _ars, _egreso, _egresoBanco, _ingreso, _cuenta;

    public PagarImpuestoTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo 1','residencia',true) RETURNING id");
        _otra = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo 2','residencia',true) RETURNING id");
        _ars = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') ON CONFLICT (code) DO UPDATE SET name=EXCLUDED.name RETURNING id");
        var ge = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos pago',false,true,false) RETURNING id");
        var gi = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos pago',false,true,true) RETURNING id");
        _egreso = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ge},'Pago de servicios',true,true) RETURNING id");
        _egresoBanco = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({ge},'Pago bancario de servicios',true,false) RETURNING id");
        _ingreso = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({gi},'Cobro varios',true,true) RETURNING id");
        _cuenta = RupiFactory.Escalar<int>("INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta demo',true) RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<int> Cargo(HttpClient admin, decimal importe = 120m, int? unidad = null, string nombre = "Luz", string periodo = "2027-03-01")
    {
        var s = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad ?? _unidad, name = nombre, serviceType = "servicio" });
        Assert.Equal(HttpStatusCode.Created, s.StatusCode);
        var id = (await Json(s)).GetProperty("id").GetInt32();
        var c = await admin.PostAsJsonAsync($"/api/tax-services/{id}/charges", new { period = periodo, dueDate = "2027-03-20", amount = importe, confirmarImporteCero = false });
        Assert.Equal(HttpStatusCode.Created, c.StatusCode);
        return (await Json(c)).GetProperty("id").GetInt32();
    }

    private object Pedido(decimal importe, int? unidad = null, int? operacion = null, string? planilla = "P-100", int? cuenta = null, string fecha = "2027-03-18", string? concepto = null) =>
        new { businessUnitId = unidad, cashOperationId = operacion ?? _egreso, currencyId = _ars, paymentDate = fecha, amount = importe, bankAccountId = cuenta, receiptNumber = planilla, paidTo = "Empresa demo", observations = concepto };

    private static Task<HttpResponseMessage> Pagar(HttpClient c, int cargo, object pedido) => c.PostAsJsonAsync($"/api/charges/{cargo}/pay", pedido);
    private static int Movimientos() => RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements");
    private static int Pagado(int cargo) => RupiFactory.Escalar<int>($"SELECT count(*) FROM tax_service_charges WHERE id={cargo} AND paid_date IS NOT NULL");

    // CA1 [normal] T-HU09c-1: el pago, con la unidad por defecto o con otra elegida, saca el cargo de «Para pagar» y deja el egreso en caja.
    [Fact]
    public async Task HU09c_Registra_PagoUnidadDefectoEditable_SalePagar()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var r = await Pagar(admin, cargo, Pedido(120m, unidad: _unidad));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        var mov = j.GetProperty("id").GetInt32();
        Assert.Equal(0m, j.GetProperty("interest").GetDecimal());

        var lista = (await Json(await admin.GetAsync("/api/charges/to-pay"))).GetProperty("items").EnumerateArray().ToList();
        Assert.DoesNotContain(lista, i => i.GetProperty("id").GetInt32() == cargo);
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM tax_service_charges c JOIN cash_movements m ON m.id=c.cash_movement_id JOIN cash_operations o ON o.id=m.cash_operation_id JOIN cash_operation_groups g ON g.id=o.cash_operation_group_id " +
            $"WHERE c.id={cargo} AND c.cash_movement_id={mov} AND c.paid_amount=120 AND c.paid_date='2027-03-18' AND m.amount=120 AND m.business_unit_id={_unidad} AND m.movement_date='2027-03-18' AND g.is_income=false AND m.is_voided=false"));

        // La unidad se puede cambiar: el egreso sale de la residencia elegida.
        var otro = await Cargo(admin, 60m, nombre: "Gas");
        var r2 = await Pagar(admin, otro, Pedido(60m, unidad: _otra));
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        Assert.Equal(_otra, RupiFactory.Escalar<int>($"SELECT business_unit_id FROM cash_movements WHERE id={(await Json(r2)).GetProperty("id").GetInt32()}"));
    }

    // CA2 [borde] T-HU09c-2: un pago mayor al importe registra el total en caja y el excedente como interés en el cargo; no toca cuentas de residentes.
    [Fact]
    public async Task HU09c_Registra_PagoMayorMonto_ExcedenteRegistraComoInteres()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var r = await Pagar(admin, cargo, Pedido(130m, unidad: _unidad));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal(10m, j.GetProperty("interest").GetDecimal());
        Assert.Equal(130m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={j.GetProperty("id").GetInt32()}"));   // caja cuadra: sale lo que se pagó
        Assert.Equal(120m, RupiFactory.Escalar<decimal>($"SELECT amount FROM tax_service_charges WHERE id={cargo}"));
        Assert.Equal(130m, RupiFactory.Escalar<decimal>($"SELECT paid_amount FROM tax_service_charges WHERE id={cargo}"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_account_entries"));
        // En la cuenta corriente del servicio el interés figura aparte y el saldo queda en cero.
        var servicio = RupiFactory.Escalar<int>($"SELECT tax_service_id FROM tax_service_charges WHERE id={cargo}");
        var cuenta = await Json(await admin.GetAsync($"/api/tax-services/{servicio}/account"));
        Assert.Equal(0m, cuenta.GetProperty("saldo").GetDecimal());
        Assert.Contains(cuenta.GetProperty("movimientos").EnumerateArray(), m => m.GetProperty("tipo").GetString() == "interes" && m.GetProperty("importe").GetDecimal() == 10m);
    }

    // CA3 [error] T-HU09c-3: sin unidad de gestión (o con una que no existe o está inactiva) se rechaza y no queda nada a medias.
    [Fact]
    public async Task HU09c_Registra_PagoSinUnidadGestion_Rechaza()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var inactiva = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia cerrada','residencia',false) RETURNING id");
        foreach (var unidad in new int?[] { null, 999999, inactiva })
        {
            var r = await Pagar(admin, cargo, Pedido(120m, unidad: unidad));
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("businessUnitId", (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString());
        }
        Assert.Equal(0, Movimientos());
        Assert.Equal(0, Pagado(cargo));
    }

    // CA4 [normal] T-HU09c-4: el cartel dice qué se hizo y el historial guarda usuario, fecha y detalle (el pago y el egreso).
    [Fact]
    public async Task HU09c_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var r = await Pagar(admin, cargo, Pedido(130m, unidad: _unidad));
        var j = await Json(r);
        var mensaje = j.GetProperty("mensaje").GetString();
        Assert.Contains("Luz", mensaje);
        Assert.Contains("03/2027", mensaje);
        Assert.Contains("130,00", mensaje);
        Assert.Contains("10,00", mensaje);   // el interés
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log a JOIN users u ON u.id=a.user_id WHERE u.user_name='{RupiFactory.AdminUser}' AND a.action='pagar' AND a.table_name='tax_service_charges' " +
            $"AND a.record_id={cargo} AND a.business_unit_id={_unidad} AND a.detail LIKE '%130%' AND a.action_at IS NOT NULL"));
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log a WHERE a.action='crear' AND a.table_name='cash_movements' AND a.record_id={j.GetProperty("id").GetInt32()}"));
    }

    [Fact]
    public async Task HU09c_Registra_PagoMenorAlImporte_Rechaza409SinPagoParcial()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var r = await Pagar(admin, cargo, Pedido(119.99m, unidad: _unidad));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("pago parcial", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(0, Movimientos());
        Assert.Equal(0, Pagado(cargo));
    }

    [Fact]
    public async Task HU09c_Registra_CargoYaPagado_Rechaza409YNoDuplicaElEgreso()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        Assert.Equal(HttpStatusCode.OK, (await Pagar(admin, cargo, Pedido(120m, unidad: _unidad))).StatusCode);
        var otra = await Pagar(admin, cargo, Pedido(120m, unidad: _unidad));
        Assert.Equal(HttpStatusCode.Conflict, otra.StatusCode);
        Assert.Contains("ya está pagado", (await Json(otra)).GetProperty("mensaje").GetString());
        Assert.Equal(1, Movimientos());
    }

    [Fact]
    public async Task HU09c_Registra_DosPagosSimultaneos_SoloUnoCrea()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var rs = await Task.WhenAll(Pagar(admin, cargo, Pedido(120m, unidad: _unidad)), Pagar(admin, cargo, Pedido(120m, unidad: _unidad)), Pagar(admin, cargo, Pedido(120m, unidad: _unidad)));
        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(2, rs.Count(x => x.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, Movimientos());
    }

    [Fact]
    public async Task HU09c_Registra_CargoInexistente_Da404()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.NotFound, (await Pagar(admin, 999999, Pedido(120m, unidad: _unidad))).StatusCode);
    }

    [Fact]
    public async Task HU09c_Registra_DatosInvalidos_SenalaCampoYNoGuardaNada()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        async Task<string> Campo(object pedido)
        {
            var r = await Pagar(admin, cargo, pedido);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            return (await Json(r)).GetProperty("errores")[0].GetProperty("campo").GetString()!;
        }
        Assert.Equal("amount", await Campo(Pedido(0m, unidad: _unidad)));
        Assert.Equal("amount", await Campo(Pedido(-5m, unidad: _unidad)));
        Assert.Equal("amount", await Campo(Pedido(120.005m, unidad: _unidad)));
        Assert.Equal("cashOperationId", await Campo(Pedido(120m, unidad: _unidad, operacion: _ingreso)));     // tiene que ser un egreso
        Assert.Equal("cashOperationId", await Campo(Pedido(120m, unidad: _unidad, operacion: 999999)));
        Assert.Equal("receiptNumber", await Campo(Pedido(120m, unidad: _unidad, planilla: null)));            // efectivo pide planilla
        Assert.Equal("bankAccountId", await Campo(Pedido(120m, unidad: _unidad, operacion: _egresoBanco, planilla: null)));   // banco pide cuenta
        Assert.Equal("paymentDate", await Campo(Pedido(120m, unidad: _unidad, fecha: "1999-01-01")));
        Assert.Equal("paymentDate", await Campo(Pedido(120m, unidad: _unidad, fecha: "2099-01-01")));
        Assert.Equal(0, Movimientos());
        Assert.Equal(0, Pagado(cargo));
        // Por banco, con cuenta y sin planilla, es válido.
        Assert.Equal(HttpStatusCode.OK, (await Pagar(admin, cargo, Pedido(120m, unidad: _unidad, operacion: _egresoBanco, planilla: null, cuenta: _cuenta))).StatusCode);
    }

    [Fact]
    public async Task HU09c_Registra_SinConcepto_UsaUnoPorOmision()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var mov = (await Json(await Pagar(admin, cargo, Pedido(120m, unidad: _unidad)))).GetProperty("id").GetInt32();
        Assert.Equal("Pago Luz 03/2027", RupiFactory.Escalar<string>($"SELECT observations FROM cash_movements WHERE id={mov}"));
    }

    [Fact]
    public async Task HU09c_Registra_UsuarioSinPermisoModificarImpuestos_Rechaza()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var id = await _f.CrearUsuario(admin, "p_ver", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "impuestos", true, false);
        var solo = await _f.ClienteConSesion("p_ver", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.Forbidden, (await Pagar(solo, cargo, Pedido(120m, unidad: _unidad))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Pagar(_f.CreateClient(), cargo, Pedido(120m, unidad: _unidad))).StatusCode);
        Assert.Equal(0, Movimientos());
    }

    // Un movimiento que pagó un impuesto o servicio no se anula, no cambia de importe y sigue siendo un egreso.
    [Fact]
    public async Task HU09c_MovimientoQuePagoUnCargo_NoSeAnulaNiCambiaImporte()
    {
        var admin = await Admin();
        var cargo = await Cargo(admin, 120m);
        var mov = (await Json(await Pagar(admin, cargo, Pedido(130m, unidad: _unidad)))).GetProperty("id").GetInt32();

        var anular = await admin.PostAsync($"/api/cash-movements/{mov}/void", null);
        Assert.Equal(HttpStatusCode.Conflict, anular.StatusCode);
        Assert.Equal("El movimiento pagó un impuesto o servicio: no se puede anular", (await Json(anular)).GetProperty("mensaje").GetString());
        Assert.False(RupiFactory.Escalar<bool>($"SELECT is_voided FROM cash_movements WHERE id={mov}"));

        object Edicion(decimal importe, int operacion, string fecha = "2027-03-18", string concepto = "Pago Luz corregido") =>
            new { businessUnitId = _unidad, cashOperationId = operacion, currencyId = _ars, movementDate = fecha, amount = importe, receiptNumber = "P-100", paidTo = "Empresa demo", observations = concepto };
        var importe = await admin.PutAsJsonAsync($"/api/cash-movements/{mov}", Edicion(140m, _egreso));
        Assert.Equal(HttpStatusCode.Conflict, importe.StatusCode);
        Assert.Contains("importe", (await Json(importe)).GetProperty("mensaje").GetString());
        var ingreso = await admin.PutAsJsonAsync($"/api/cash-movements/{mov}", Edicion(130m, _ingreso));
        Assert.Equal(HttpStatusCode.BadRequest, ingreso.StatusCode);
        Assert.Equal("cashOperationId", (await Json(ingreso)).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(130m, RupiFactory.Escalar<decimal>($"SELECT amount FROM cash_movements WHERE id={mov}"));

        // Lo demás sí se corrige; si cambia la fecha, el cargo conserva la misma fecha de pago.
        var ok = await admin.PutAsJsonAsync($"/api/cash-movements/{mov}", Edicion(130m, _egreso, fecha: "2027-03-19"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM tax_service_charges WHERE id={cargo} AND paid_date='2027-03-19'"));
        Assert.Equal("Pago Luz corregido", RupiFactory.Escalar<string>($"SELECT observations FROM cash_movements WHERE id={mov}"));
    }
}
