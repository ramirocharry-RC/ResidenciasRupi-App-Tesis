using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU09a (gestionar impuestos y servicios), HU09b (cargar un período) y HU09d ("Para pagar" y cuenta corriente):
/// un test por criterio, con los nombres del plan (docs/testing). API real contra PostgreSQL real; datos inventados.
/// HU09c (registrar pago) no está en esta pasada: los pagos se insertan directo en la base.</summary>
public class ImpuestosTests : IDisposable
{
    private readonly RupiFactory _f;

    public ImpuestosTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    /// <summary>Unidad de negocio inventada (directo en la base: su ABM es HU12).</summary>
    private static int Unidad(string nombre = "Residencia demo 1", bool activa = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO business_units(name,unit_type,is_active) VALUES ('{nombre}','residencia',{activa}) RETURNING id");

    private static async Task<int> CrearServicio(HttpClient c, int unidad, string nombre = "Luz", string tipo = "servicio")
    {
        var r = await c.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = nombre, serviceType = tipo });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static Task<HttpResponseMessage> Cargar(HttpClient c, int servicio, string periodo, string vence, decimal importe, bool confirmar = false) =>
        c.PostAsJsonAsync($"/api/tax-services/{servicio}/charges",
            new { period = periodo, dueDate = vence, amount = importe, confirmarImporteCero = confirmar });

    private static async Task<int> CargarOk(HttpClient c, int servicio, string periodo, string vence, decimal importe)
    {
        var r = await Cargar(c, servicio, periodo, vence, importe);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Robustez_ListasDeImpuestos_PaginanConTotalYTopeDe100()
    {
        var admin = await Admin();
        var unidad = Unidad();
        for (var i = 1; i <= 3; i++)
        {
            var id = await CrearServicio(admin, unidad, $"Servicio pag {i}");
            await CargarOk(admin, id, "2027-03-01", "2027-03-10", 100m + i);
        }
        foreach (var url in new[] { "/api/tax-services", "/api/charges/to-pay" })
        {
            var dos = await admin.GetFromJsonAsync<JsonElement>(url + "?tamano=2");
            Assert.Equal(2, dos.GetProperty("items").GetArrayLength());
            Assert.Equal(3, dos.GetProperty("total").GetInt32());
            Assert.Equal(100, (await admin.GetFromJsonAsync<JsonElement>(url + "?tamano=100000")).GetProperty("tamano").GetInt32());
            Assert.Equal(20, (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("tamano").GetInt32());
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(url + "?pagina=0")).StatusCode);
        }
    }

    private static async Task<List<JsonElement>> ParaPagar(HttpClient c)
    {
        var r = await c.GetAsync("/api/charges/to-pay");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray().ToList();
    }

    private static async Task<JsonElement> CuentaCorriente(HttpClient c, int servicio)
    {
        var r = await c.GetAsync($"/api/tax-services/{servicio}/account");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Pago de un cargo, directo en la base (el flujo de pago es HU09c, fuera de esta pasada):
    /// un movimiento de caja (egreso) y el cargo con cash_movement_id, paid_amount y paid_date.</summary>
    private static void Pagar(int cargo, int unidad, decimal importe, string fecha)
    {
        var grupo = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Impuestos y servicios',false,true,false) RETURNING id");
        var op = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({grupo},'Pago de servicios',true,true) RETURNING id");
        var moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        var imp = importe.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var mov = RupiFactory.Escalar<int>($"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,is_income,channel,amount,receipt_number,paid_to,is_voided) VALUES ({unidad},{op},{moneda},'{fecha}',false,'efectivo',{imp},'30','Proveedor demo',false) RETURNING id");
        RupiFactory.Escalar<int>($"UPDATE tax_service_charges SET cash_movement_id={mov}, paid_amount={imp}, paid_date='{fecha}' WHERE id={cargo} RETURNING id");
    }

    // ---- HU09a Gestionar impuestos y servicios
    [Fact]
    public async Task HU09a_AgregaImpuestoServicioSu_Administrador_QuedaDisponible()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz", "servicio");
        var tasa = await CrearServicio(admin, unidad, "Tasa municipal demo", "impuesto");

        var r = await admin.GetAsync("/api/tax-services");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var lista = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray().ToList();
        var l = Assert.Single(lista, s => s.GetProperty("id").GetInt32() == luz);
        Assert.Equal("Luz", l.GetProperty("name").GetString());
        Assert.Equal("servicio", l.GetProperty("serviceType").GetString());
        Assert.Equal(unidad, l.GetProperty("businessUnitId").GetInt32());
        Assert.Equal("Residencia demo 1", l.GetProperty("businessUnitName").GetString());
        Assert.True(l.GetProperty("isActive").GetBoolean());
        Assert.Equal("impuesto", Assert.Single(lista, s => s.GetProperty("id").GetInt32() == tasa).GetProperty("serviceType").GetString());

        // Su cuenta corriente queda disponible desde el alta (vacía, saldo cero).
        var cc = await CuentaCorriente(admin, luz);
        Assert.Equal(0m, cc.GetProperty("saldo").GetDecimal());
        Assert.Empty(cc.GetProperty("movimientos").EnumerateArray());
    }

    [Fact]
    public async Task HU09a_Agrega_ItemRepetido_Rechaza()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var otra = Unidad("Residencia demo 2");
        await CrearServicio(admin, unidad, "Luz");

        var igual = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = "Luz", serviceType = "servicio" });
        var mayusculasYEspacios = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = "  LUZ ", serviceType = "impuesto" });

        Assert.Equal(HttpStatusCode.Conflict, igual.StatusCode);
        Assert.Contains("ya existe", (await igual.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(HttpStatusCode.Conflict, mayusculasYEspacios.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_services"));
        // El mismo nombre en otra residencia no es repetido (cada residencia paga su propia luz).
        await CrearServicio(admin, otra, "Luz");
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_services"));
    }

    [Fact]
    public async Task HU09a_IntentaBorrar_ItemMovimientos_Rechaza()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var conMovimientos = await CrearServicio(admin, unidad, "Luz");
        await CargarOk(admin, conMovimientos, "2027-03-01", "2027-03-20", 120.00m);
        var sinMovimientos = await CrearServicio(admin, unidad, "Agua demo");

        var r = await admin.PostAsync($"/api/tax-services/{conMovimientos}/deactivate", null);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("movimientos", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM tax_services WHERE id={conMovimientos} AND is_active"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM tax_service_charges WHERE tax_service_id={conMovimientos}"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE action='inactivar'"));

        // Sin movimientos sí se quita, pero no se borra: queda inactivo y sale de la lista.
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/tax-services/{sinMovimientos}/deactivate", null)).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM tax_services WHERE id={sinMovimientos} AND NOT is_active"));
        var lista = (await (await admin.GetAsync("/api/tax-services")).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray();
        Assert.DoesNotContain(lista, s => s.GetProperty("id").GetInt32() == sinMovimientos);
    }

    [Fact]
    public async Task HU09a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var r = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = "Luz cartel", serviceType = "servicio" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        var id = j.GetProperty("id").GetInt32();
        Assert.Contains("Luz cartel", j.GetProperty("mensaje").GetString());

        var baja = await admin.PostAsync($"/api/tax-services/{id}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, baja.StatusCode);
        var mBaja = (await baja.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString();
        Assert.Contains("Luz cartel", mBaja);

        var auditoria = $"SELECT count(*) FROM audit_log a JOIN users u ON u.id=a.user_id WHERE u.user_name='{RupiFactory.AdminUser}' " +
            $"AND a.table_name='tax_services' AND a.record_id={id} AND a.business_unit_id={unidad} AND a.action_at IS NOT NULL ";
        Assert.Equal(1, RupiFactory.Escalar<int>(auditoria + "AND a.action='crear' AND a.detail LIKE '%Luz cartel%'"));
        Assert.Equal(1, RupiFactory.Escalar<int>(auditoria + "AND a.action='inactivar' AND a.detail LIKE '%is_active%'"));
    }

    // ---- HU09b Cargar impuesto o servicio de un período
    [Fact]
    public async Task HU09b_Carga_ImpuestoPeriodo_AparecePagar()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");

        var cargo = await CargarOk(admin, luz, "2027-03-01", "2027-03-20", 120.00m);

        var p = Assert.Single(await ParaPagar(admin));
        Assert.Equal(cargo, p.GetProperty("id").GetInt32());
        Assert.Equal(luz, p.GetProperty("taxServiceId").GetInt32());
        Assert.Equal("Luz", p.GetProperty("name").GetString());
        Assert.Equal("2027-03-01", p.GetProperty("period").GetString());
        Assert.Equal("2027-03-20", p.GetProperty("dueDate").GetString());
        Assert.Equal(120.00m, p.GetProperty("amount").GetDecimal());
        Assert.Equal(120.00m, RupiFactory.Escalar<decimal>($"SELECT amount FROM tax_service_charges WHERE id={cargo} AND paid_date IS NULL AND cash_movement_id IS NULL"));
    }

    [Fact]
    public async Task HU09b_Repite_PeriodoYaCargado_Rechaza()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");
        var agua = await CrearServicio(admin, unidad, "Agua demo");
        await CargarOk(admin, luz, "2027-03-01", "2027-03-20", 120.00m);

        var repetido = await Cargar(admin, luz, "2027-03-01", "2027-03-25", 130.00m);
        var mismoMesOtroDia = await Cargar(admin, luz, "2027-03-15", "2027-03-25", 130.00m);

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Contains("ya está cargado", (await repetido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(HttpStatusCode.Conflict, mismoMesOtroDia.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM tax_service_charges WHERE tax_service_id={luz}"));
        // El mismo período en otro servicio, y otro período del mismo servicio, sí se cargan.
        await CargarOk(admin, agua, "2027-03-01", "2027-03-20", 50.00m);
        await CargarOk(admin, luz, "2027-04-01", "2027-04-20", 125.00m);
        Assert.Equal(3, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_service_charges"));
    }

    [Fact]
    public async Task HU09b_Carga_ImporteCero_PideConfirmacion()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");

        var sinConfirmar = await Cargar(admin, luz, "2027-03-01", "2027-03-20", 0m);

        Assert.Equal(HttpStatusCode.Conflict, sinConfirmar.StatusCode);
        var j = await sinConfirmar.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(j.GetProperty("requiereConfirmacion").GetBoolean());
        Assert.Contains("cero", j.GetProperty("mensaje").GetString());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_service_charges"));

        var confirmado = await Cargar(admin, luz, "2027-03-01", "2027-03-20", 0m, confirmar: true);
        Assert.Equal(HttpStatusCode.Created, confirmado.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_service_charges WHERE amount = 0"));
    }

    [Fact]
    public async Task HU09b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");

        var r = await Cargar(admin, luz, "2027-03-01", "2027-03-20", 120.00m);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        var cargo = j.GetProperty("id").GetInt32();
        var mensaje = j.GetProperty("mensaje").GetString();

        Assert.Contains("Luz", mensaje);
        Assert.Contains("03/2027", mensaje);
        Assert.Contains("120,00", mensaje);
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log a JOIN users u ON u.id=a.user_id WHERE u.user_name='{RupiFactory.AdminUser}' " +
            $"AND a.action='crear' AND a.table_name='tax_service_charges' AND a.record_id={cargo} AND a.business_unit_id={unidad} " +
            "AND a.detail LIKE '%2027-03-01%' AND a.detail LIKE '%120%' AND a.action_at IS NOT NULL"));
    }

    // ---- HU09d Lista "Para pagar" y cuenta corriente del servicio
    [Fact]
    public async Task HU09d_AbrePagar_ImpuestosPendientes_ListanVencimiento()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");
        var tasa = await CrearServicio(admin, unidad, "Tasa municipal demo", "impuesto");
        // Cargados fuera de orden: el que vence último primero.
        var vence25 = await CargarOk(admin, luz, "2027-04-01", "2027-04-25", 125.00m);
        var vence10 = await CargarOk(admin, tasa, "2027-04-01", "2027-04-10", 60.00m);
        var pagado = await CargarOk(admin, luz, "2027-03-01", "2027-03-20", 120.00m);
        Pagar(pagado, unidad, 120.00m, "2027-03-18");

        var lista = await ParaPagar(admin);

        Assert.Equal(new[] { vence10, vence25 }, lista.Select(p => p.GetProperty("id").GetInt32()).ToArray());
        Assert.Equal("Tasa municipal demo", lista[0].GetProperty("name").GetString());
        Assert.Equal("impuesto", lista[0].GetProperty("serviceType").GetString());
        Assert.Equal("Residencia demo 1", lista[0].GetProperty("businessUnitName").GetString());
        Assert.Equal("2027-04-10", lista[0].GetProperty("dueDate").GetString());
    }

    [Fact]
    public async Task HU09d_AbreSuCuentaCorriente_Servicio_VenCargasPagos()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");
        var marzo = await CargarOk(admin, luz, "2027-03-01", "2027-03-20", 120.00m);
        await CargarOk(admin, luz, "2027-04-01", "2027-04-20", 125.00m);
        Pagar(marzo, unidad, 120.00m, "2027-03-18");

        var cc = await CuentaCorriente(admin, luz);

        Assert.Equal("Luz", cc.GetProperty("name").GetString());
        var movs = cc.GetProperty("movimientos").EnumerateArray().ToList();
        Assert.Equal(new[] { "carga", "pago", "carga" }, movs.Select(m => m.GetProperty("tipo").GetString()).ToArray());
        Assert.Equal(new[] { "2027-03-01", "2027-03-18", "2027-04-01" }, movs.Select(m => m.GetProperty("fecha").GetString()).ToArray());
        Assert.Equal(new[] { 120.00m, 120.00m, 125.00m }, movs.Select(m => m.GetProperty("importe").GetDecimal()).ToArray());
        Assert.Equal(new[] { 120.00m, 0m, 125.00m }, movs.Select(m => m.GetProperty("saldo").GetDecimal()).ToArray());
        Assert.Equal(125.00m, cc.GetProperty("saldo").GetDecimal());
    }

    [Fact]
    public async Task HU09d_Abre_ServicioSinMovimientos_MuestraSaldoCero()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var agua = await CrearServicio(admin, unidad, "Agua demo");
        // Otro servicio con movimientos, para comprobar que no se mezclan.
        var luz = await CrearServicio(admin, unidad, "Luz");
        await CargarOk(admin, luz, "2027-03-01", "2027-03-20", 120.00m);

        var cc = await CuentaCorriente(admin, agua);

        Assert.Equal(0m, cc.GetProperty("saldo").GetDecimal());
        Assert.Empty(cc.GetProperty("movimientos").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/tax-services/9999/account")).StatusCode);
    }

    [Fact]
    public async Task HU09d_AbrePagar_UsuarioSinPermisoVer_Rechaza()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");
        await CargarOk(admin, luz, "2027-03-01", "2027-03-20", 120.00m);
        // Con permisos en otro módulo (caja), pero no en impuestos.
        var cajeroId = await _f.CrearUsuario(admin, "cajero_imp", "Cajero-imp-123");
        await _f.Permisos(admin, cajeroId, "caja", true, true);
        var cajero = await _f.ClienteConSesion("cajero_imp", "Cajero-imp-123");

        var r = await cajero.GetAsync("/api/charges/to-pay");

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cajero.GetAsync($"/api/tax-services/{luz}/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cajero.GetAsync("/api/tax-services")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/charges/to-pay")).StatusCode);
    }

    // ---- Control de acceso en el backend (RNF02, D5 de la DoD): extra, no está en la matriz
    [Fact]
    public async Task HU09_ModificaImpuestos_UsuarioSoloVer_BackendRechaza()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var luz = await CrearServicio(admin, unidad, "Luz");
        var lectorId = await _f.CrearUsuario(admin, "lector_imp", "Lector-imp-123");
        await _f.Permisos(admin, lectorId, "impuestos", true, false);
        var lector = await _f.ClienteConSesion("lector_imp", "Lector-imp-123");

        Assert.Equal(HttpStatusCode.OK, (await lector.GetAsync("/api/tax-services")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await lector.GetAsync("/api/charges/to-pay")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await lector.GetAsync($"/api/tax-services/{luz}/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lector.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = "Gas demo", serviceType = "servicio" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Cargar(lector, luz, "2027-03-01", "2027-03-20", 120.00m)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lector.PostAsync($"/api/tax-services/{luz}/deactivate", null)).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_services WHERE is_active"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_service_charges"));
    }

    // ---- Validación de entrada (FluentValidation en el backend): extra
    [Fact]
    public async Task HU09_Guarda_DatosNoValidos_SenalaCampo()
    {
        var admin = await Admin();
        var unidad = Unidad();
        var cerrada = Unidad("Residencia demo cerrada", activa: false);
        var luz = await CrearServicio(admin, unidad, "Luz");

        var tipo = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = "Gas demo", serviceType = "tributo" });
        var sinNombre = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = unidad, name = "", serviceType = "servicio" });
        var sinUnidad = await admin.PostAsJsonAsync("/api/tax-services", new { name = "Gas demo", serviceType = "servicio" });
        var unidadInactiva = await admin.PostAsJsonAsync("/api/tax-services", new { businessUnitId = cerrada, name = "Gas demo", serviceType = "servicio" });
        var negativo = await Cargar(admin, luz, "2027-03-01", "2027-03-20", -5m);
        var sinVencimiento = await admin.PostAsJsonAsync($"/api/tax-services/{luz}/charges", new { period = "2027-03-01", amount = 120.00m });

        Assert.Contains("serviceType", Campos(await tipo.Content.ReadFromJsonAsync<JsonElement>(), tipo));
        Assert.Contains("name", Campos(await sinNombre.Content.ReadFromJsonAsync<JsonElement>(), sinNombre));
        Assert.Contains("businessUnitId", Campos(await sinUnidad.Content.ReadFromJsonAsync<JsonElement>(), sinUnidad));
        Assert.Contains("businessUnitId", Campos(await unidadInactiva.Content.ReadFromJsonAsync<JsonElement>(), unidadInactiva));
        Assert.Contains("amount", Campos(await negativo.Content.ReadFromJsonAsync<JsonElement>(), negativo));
        Assert.Contains("dueDate", Campos(await sinVencimiento.Content.ReadFromJsonAsync<JsonElement>(), sinVencimiento));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_services"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM tax_service_charges"));
    }

    private static List<string?> Campos(JsonElement j, HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        return j.GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();
    }
}
