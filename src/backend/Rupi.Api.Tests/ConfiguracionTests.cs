using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU17a (operaciones y grupos de caja) y HU17b (monedas y menús): un test por criterio, con los nombres del
/// plan (docs/testing/Matriz-criterio-caso-de-prueba.csv). Corren contra PostgreSQL real. Datos inventados.</summary>
public class ConfiguracionTests : IDisposable
{
    private readonly RupiFactory _f;

    public ConfiguracionTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private async Task<HttpClient> UsuarioCon(HttpClient admin, string user, string modulo, bool ver, bool modificar)
    {
        var id = await _f.CrearUsuario(admin, user, "Clave-larga-1234");
        await _f.Permisos(admin, id, modulo, ver, modificar);
        return await _f.ClienteConSesion(user, "Clave-larga-1234");
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<int> CrearGrupo(HttpClient admin, string nombre, bool esIngreso)
    {
        var r = await admin.PostAsJsonAsync("/api/cash-operation-groups", new { name = nombre, isHeader = false, isIncome = esIngreso });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await Json(r)).GetProperty("id").GetInt32();
    }

    private static async Task<int> CrearOperacion(HttpClient admin, int grupoId, string nombre, bool esEfectivo)
    {
        var r = await admin.PostAsJsonAsync("/api/cash-operations", new { cashOperationGroupId = grupoId, name = nombre, isCash = esEfectivo });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await Json(r)).GetProperty("id").GetInt32();
    }

    /// <summary>Un movimiento de caja cargado directo en la base (HU04 todavía no tiene API): deja "en uso" la operación y la moneda.</summary>
    private static void MovimientoQueUsa(int operacionId, int monedaId)
    {
        var unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo 1','residencia',true) RETURNING id");
        RupiFactory.Escalar<int>($@"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,receipt_number,is_voided)
            VALUES ({unidad},{operacionId},{monedaId},'2027-03-05','efectivo',300.00,'15',false) RETURNING id");
    }

    private static List<string> Nombres(JsonElement lista, string propiedad = "name") =>
        lista.EnumerateArray().Select(e => e.GetProperty(propiedad).GetString()!).ToList();

    // ---- Paginación de las listas de administración (regla del PR 29)
    [Fact]
    public async Task Robustez_ListasDeConfiguracion_PaginanConTotalYTopeDe100()
    {
        var admin = await Admin();
        for (var i = 1; i <= 3; i++) await CrearGrupo(admin, $"Grupo pag {i}", esIngreso: true);
        foreach (var url in new[] { "/api/cash-operation-groups", "/api/cash-operations", "/api/bank-accounts" })
        {
            var dos = await Json(await admin.GetAsync(url + "?tamano=2"));
            Assert.Equal(2, dos.GetProperty("tamano").GetInt32());
            Assert.Equal(100, (await Json(await admin.GetAsync(url + "?tamano=100000"))).GetProperty("tamano").GetInt32());
            Assert.Equal(20, (await Json(await admin.GetAsync(url))).GetProperty("tamano").GetInt32());
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(url + "?pagina=0")).StatusCode);
        }
        var grupos = await Json(await admin.GetAsync("/api/cash-operation-groups?tamano=2"));
        Assert.Equal(2, grupos.GetProperty("items").GetArrayLength());
        Assert.Equal(3, grupos.GetProperty("total").GetInt32());
    }

    // HU09c: quien paga un impuesto o servicio elige operación, moneda y cuenta: puede leer esos catálogos con «ver» en Impuestos, pero no cambiarlos ni leer los demás.
    [Fact]
    public async Task HU09c_CatalogosDelPago_UsuarioConImpuestos_LeeLosTresYNoModificaNiLeeOtros()
    {
        var admin = await Admin();
        var impuestos = await UsuarioCon(admin, "imp_ver_test", "impuestos", ver: true, modificar: true);
        foreach (var url in new[] { "/api/cash-operations/disponibles", "/api/currencies", "/api/bank-accounts/disponibles", "/api/business-units" })
            Assert.Equal(HttpStatusCode.OK, (await impuestos.GetAsync(url)).StatusCode);
        // Solo lectura de esos tres: el resto de Configuración sigue cerrado.
        foreach (var url in new[] { "/api/cash-operations", "/api/cash-operation-groups", "/api/bank-accounts", "/api/cash-operation-groups/disponibles" })
            Assert.Equal(HttpStatusCode.Forbidden, (await impuestos.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await impuestos.PostAsJsonAsync("/api/currencies", new { code = "EUR", name = "Euro" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await impuestos.PostAsJsonAsync("/api/business-units", new { name = "Intrusa", unitType = "residencia" })).StatusCode);
        // Un módulo ajeno no gana nada.
        var reservas = await UsuarioCon(admin, "res_ver_test", "reservas", ver: true, modificar: true);
        foreach (var url in new[] { "/api/cash-operations/disponibles", "/api/currencies", "/api/bank-accounts/disponibles", "/api/business-units" })
            Assert.Equal(HttpStatusCode.Forbidden, (await reservas.GetAsync(url)).StatusCode);
    }

    // ---- HU17a Operaciones y grupos de caja
    [Fact]
    public async Task HU17a_DefineOperacionSuGrupo_Administrador_QuedaDisponibleRegistrarCaja()
    {
        var admin = await Admin();
        var grupo = await CrearGrupo(admin, "Cobranzas", esIngreso: true);
        await CrearOperacion(admin, grupo, "Cobranza cuota", esEfectivo: true);

        // Quien registra caja (permiso Caja) recibe la operación con su grupo en la lista para registrar.
        var caja = await UsuarioCon(admin, "caja_test", "caja", ver: true, modificar: true);
        var r = await caja.GetAsync("/api/cash-operations/disponibles");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var op = (await Json(r)).EnumerateArray().Single(e => e.GetProperty("name").GetString() == "Cobranza cuota");
        Assert.Equal(grupo, op.GetProperty("cashOperationGroupId").GetInt32());
        Assert.Equal("Cobranzas", op.GetProperty("groupName").GetString());
        Assert.True(op.GetProperty("isCash").GetBoolean());
        Assert.True(op.GetProperty("isIncome").GetBoolean());

        // Definir operaciones exige "modificar" en Configuración, validado en el backend (RNF02).
        Assert.Equal(HttpStatusCode.Forbidden, (await caja.PostAsJsonAsync("/api/cash-operations",
            new { cashOperationGroupId = grupo, name = "Intrusa", isCash = true })).StatusCode);
        var lectura = await UsuarioCon(admin, "config_ver_test", "configuracion", ver: true, modificar: false);
        Assert.Equal(HttpStatusCode.OK, (await lectura.GetAsync("/api/cash-operations")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lectura.PostAsJsonAsync("/api/cash-operation-groups",
            new { name = "Intruso", isHeader = false, isIncome = false })).StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_operations WHERE name='Intrusa'"));
    }

    /// <summary>Decisión 5.1 de Ramiro (13/12): una operación no se borra, solo se inactiva (tenga o no movimientos).</summary>
    [Fact]
    public async Task HU17a_Operacion_NoSeBorra_SoloSeInactiva()
    {
        var admin = await Admin();
        var grupo = await CrearGrupo(admin, "Cobranzas", esIngreso: true);
        var sinUso = await CrearOperacion(admin, grupo, "Operación sin uso", esEfectivo: true);
        var conUso = await CrearOperacion(admin, grupo, "Cobranza cuota", esEfectivo: true);
        var moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        MovimientoQueUsa(conUso, moneda);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"/api/cash-operations/{sinUso}")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"/api/cash-operations/{conUso}")).StatusCode);
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_operations WHERE is_active"));

        var r = await admin.PutAsJsonAsync($"/api/cash-operations/{conUso}", new { cashOperationGroupId = grupo, name = "Cobranza cuota", isCash = true, isActive = false });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM cash_operations WHERE id={conUso} AND NOT is_active"));
    }

    /// <summary>Mismo invariante que el del grupo: una operación con movimientos no se mueve a un grupo de otro tipo (daría vuelta el signo del histórico).</summary>
    [Fact]
    public async Task HU17_Operacion_ConMovimientos_NoSeMueveAGrupoDeOtroTipo()
    {
        var admin = await Admin();
        var ingresos = await CrearGrupo(admin, "Ingresos A", esIngreso: true);
        var otrosIngresos = await CrearGrupo(admin, "Ingresos B", esIngreso: true);
        var egresos = await CrearGrupo(admin, "Egresos A", esIngreso: false);
        var usada = await CrearOperacion(admin, ingresos, "Operación con uso", esEfectivo: true);
        var libre = await CrearOperacion(admin, ingresos, "Operación sin uso", esEfectivo: true);
        var moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        MovimientoQueUsa(usada, moneda);

        var rechazo = await admin.PutAsJsonAsync($"/api/cash-operations/{usada}", new { cashOperationGroupId = egresos, name = "Operación con uso", isCash = true, isActive = true });
        Assert.Equal(HttpStatusCode.Conflict, rechazo.StatusCode);
        Assert.Equal(ingresos, RupiFactory.Escalar<int>($"SELECT cash_operation_group_id FROM cash_operations WHERE id={usada}"));
        // Mover entre grupos del mismo tipo, o mover una operación sin movimientos a otro tipo, sigue permitido.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/cash-operations/{usada}", new { cashOperationGroupId = otrosIngresos, name = "Operación con uso", isCash = true, isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/cash-operations/{libre}", new { cashOperationGroupId = egresos, name = "Operación sin uso", isCash = true, isActive = true })).StatusCode);
    }

    /// <summary>Decisión 5.4: inactivar un grupo con operaciones activas está permitido; sus operaciones dejan de ofrecerse.</summary>
    [Fact]
    public async Task HU17a_InactivaGrupo_ConOperacionesActivas_Permitido()
    {
        var admin = await Admin();
        var grupo = await CrearGrupo(admin, "Grupo con operaciones", esIngreso: true);
        await CrearOperacion(admin, grupo, "Operación del grupo", esEfectivo: true);

        var r = await admin.PutAsJsonAsync($"/api/cash-operation-groups/{grupo}", new { name = "Grupo con operaciones", isHeader = false, isIncome = true, isActive = false });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.DoesNotContain("Operación del grupo", Nombres(await Json(await admin.GetAsync("/api/cash-operations/disponibles"))));
    }

    /// <summary>Decisión 5.5: nombres de grupos, operaciones y cuentas únicos, sin distinguir mayúsculas ni espacios de los bordes.</summary>
    [Fact]
    public async Task HU17_Nombres_Unicos_SinDistinguirMayusculas()
    {
        var admin = await Admin();
        var grupo = await CrearGrupo(admin, "Cobranzas", esIngreso: true);
        var otroGrupo = await CrearGrupo(admin, "Mantenimiento", esIngreso: false);
        await CrearOperacion(admin, grupo, "Cobranza cuota", esEfectivo: true);
        var ob = await CrearOperacion(admin, otroGrupo, "Compra de insumos", esEfectivo: true);
        var rc = await admin.PostAsJsonAsync("/api/bank-accounts", new { name = "Cuenta Banco A" });
        Assert.Equal(HttpStatusCode.Created, rc.StatusCode);
        var rb = await admin.PostAsJsonAsync("/api/bank-accounts", new { name = "Cuenta Banco B" });
        var cuentaB = (await Json(rb)).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/cash-operation-groups", new { name = "  COBRANZAS ", isHeader = false, isIncome = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/cash-operations", new { cashOperationGroupId = otroGrupo, name = "cobranza CUOTA", isCash = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/bank-accounts", new { name = "cuenta banco a" })).StatusCode);
        // Renombrar a uno existente también se rechaza; guardar con su propio nombre (otra capitalización) sí.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/cash-operations/{ob}", new { cashOperationGroupId = otroGrupo, name = "COBRANZA CUOTA", isCash = true, isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/bank-accounts/{cuentaB}", new { name = "Cuenta Banco A", isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/bank-accounts/{cuentaB}", new { name = "CUENTA BANCO B", isActive = true })).StatusCode);
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_operation_groups"));
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM bank_accounts"));
    }

    [Fact]
    public async Task HU17a_Inactiva_GrupoSinOperaciones_DejaOfrecerse()
    {
        var admin = await Admin();
        var grupo = await CrearGrupo(admin, "Grupo sin uso", esIngreso: false);
        Assert.Contains("Grupo sin uso", Nombres(await Json(await admin.GetAsync("/api/cash-operation-groups/disponibles"))));

        var r = await admin.PutAsJsonAsync($"/api/cash-operation-groups/{grupo}",
            new { name = "Grupo sin uso", isHeader = false, isIncome = false, isActive = false });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.DoesNotContain("Grupo sin uso", Nombres(await Json(await admin.GetAsync("/api/cash-operation-groups/disponibles"))));
        // No se borra: sigue en el catálogo completo, inactivo.
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM cash_operation_groups WHERE id={grupo} AND NOT is_active"));
        // Tampoco se ofrece para definir operaciones nuevas.
        var op = await admin.PostAsJsonAsync("/api/cash-operations", new { cashOperationGroupId = grupo, name = "Operación huérfana", isCash = true });
        Assert.Equal(HttpStatusCode.Conflict, op.StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_operations"));
    }

    /// <summary>Revisión QA del PR #33: editar un grupo sin "isHeader" no debe pisar la cabecera con false (ni auditarlo
    /// como cambio). Se rechaza con 400 y el error señala el campo, como el resto de los datos obligatorios de la edición.</summary>
    [Fact]
    public async Task HU17a_EditarGrupo_SinIsHeader_Rechaza400SinTocarLaCabecera()
    {
        var admin = await Admin();
        var r0 = await admin.PostAsJsonAsync("/api/cash-operation-groups", new { name = "Ingresos varios", isHeader = true, isIncome = true });
        Assert.Equal(HttpStatusCode.Created, r0.StatusCode);
        var grupo = (await Json(r0)).GetProperty("id").GetInt32();

        var r = await admin.PutAsJsonAsync($"/api/cash-operation-groups/{grupo}", new { name = "Ingresos varios", isIncome = true, isActive = true });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var error = (await Json(r)).GetProperty("errores")[0];
        Assert.Equal("isHeader", error.GetProperty("campo").GetString());
        Assert.Equal("Indicá si el grupo es cabecera", error.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM cash_operation_groups WHERE id={grupo} AND is_header"));
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_operation_groups' AND record_id={grupo} AND action<>'crear'"));
    }

    [Fact]
    public async Task HU17a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var rg = await admin.PostAsJsonAsync("/api/cash-operation-groups", new { name = "Mantenimiento", isHeader = false, isIncome = false });
        var jg = await Json(rg);
        Assert.Contains("Mantenimiento", jg.GetProperty("mensaje").GetString());
        var grupo = jg.GetProperty("id").GetInt32();

        var ro = await admin.PostAsJsonAsync("/api/cash-operations", new { cashOperationGroupId = grupo, name = "Compra de insumos", isCash = true });
        var jo = await Json(ro);
        Assert.Contains("Compra de insumos", jo.GetProperty("mensaje").GetString());
        var op = jo.GetProperty("id").GetInt32();

        var ri = await admin.PutAsJsonAsync($"/api/cash-operations/{op}", new { cashOperationGroupId = grupo, name = "Compra de insumos", isCash = true, isActive = false });
        var cartel = (await Json(ri)).GetProperty("mensaje").GetString()!;
        Assert.Contains("inactivó", cartel);
        Assert.Contains("Compra de insumos", cartel);

        var adminId = RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_operation_groups' AND action='crear' AND record_id={grupo} AND user_id={adminId} AND detail LIKE '%Mantenimiento%'"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_operations' AND action='crear' AND record_id={op} AND user_id={adminId}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='cash_operations' AND action='inactivar' AND record_id={op} AND detail LIKE '%antes%' AND detail LIKE '%despues%'"));
    }

    // ---- HU17b Monedas y menús
    [Fact]
    public async Task HU17b_AgregaMoneda_Administrador_QuedaDisponibleCaja()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/currencies", new { code = "USD", name = "Dólar" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        var caja = await UsuarioCon(admin, "caja_mon_test", "caja", ver: true, modificar: true);
        var lista = await caja.GetAsync("/api/currencies");
        Assert.Equal(HttpStatusCode.OK, lista.StatusCode);
        Assert.Contains("USD", Nombres(await Json(lista), "code"));

        // Agregar monedas exige "modificar" en Configuración (RNF02) y el código es de 3 letras.
        Assert.Equal(HttpStatusCode.Forbidden, (await caja.PostAsJsonAsync("/api/currencies", new { code = "EUR", name = "Euro" })).StatusCode);
        var corta = await admin.PostAsJsonAsync("/api/currencies", new { code = "US", name = "Corta" });
        Assert.Equal(HttpStatusCode.BadRequest, corta.StatusCode);
        // Cada error señala su campo (pantalla P-11: el error se muestra junto al campo), con el nombre del JSON del pedido.
        var error = (await Json(corta)).GetProperty("errores")[0];
        Assert.Equal("code", error.GetProperty("campo").GetString());
        Assert.Contains("3 letras", error.GetProperty("mensaje").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/currencies", new { code = "USD", name = "Repetida" })).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM currencies"));
    }

    /// <summary>El tipo de un movimiento se deriva del grupo (sin columna is_income): un grupo con movimientos no puede cambiar de ingreso a egreso.</summary>
    [Fact]
    public async Task HU17_Grupo_ConMovimientos_NoCambiaDeIngresoAEgreso()
    {
        var admin = await Admin();
        var moneda = (await Json(await admin.PostAsJsonAsync("/api/currencies", new { code = "ARS", name = "Peso" }))).GetProperty("id").GetInt32();
        var usado = await CrearGrupo(admin, "Grupo con movimientos", esIngreso: true);
        var libre = await CrearGrupo(admin, "Grupo sin movimientos", esIngreso: true);
        var op = await CrearOperacion(admin, usado, "Operación usada", true);
        MovimientoQueUsa(op, moneda);

        var rechazo = await admin.PutAsJsonAsync($"/api/cash-operation-groups/{usado}", new { name = "Grupo con movimientos", isHeader = false, isIncome = false, isActive = true });
        Assert.Equal(HttpStatusCode.Conflict, rechazo.StatusCode);
        Assert.True(RupiFactory.Escalar<bool>($"SELECT is_income FROM cash_operation_groups WHERE id={usado}"));
        // Cambiar otro dato del mismo grupo, o el tipo de un grupo sin movimientos, sigue permitido.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/cash-operation-groups/{usado}", new { name = "Grupo renombrado", isHeader = false, isIncome = true, isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/cash-operation-groups/{libre}", new { name = "Grupo sin movimientos", isHeader = false, isIncome = false, isActive = true })).StatusCode);
    }

    /// <summary>Decisión 5.2: una moneda no se borra. Decisión 5.6: el código de una moneda en uso no se puede cambiar.</summary>
    [Fact]
    public async Task HU17b_Moneda_NoSeBorra_YSuCodigoEnUsoNoCambia()
    {
        var admin = await Admin();
        var rm = await admin.PostAsJsonAsync("/api/currencies", new { code = "ARS", name = "Peso" });
        var moneda = (await Json(rm)).GetProperty("id").GetInt32();
        var libre = (await Json(await admin.PostAsJsonAsync("/api/currencies", new { code = "USD", name = "Dólar" }))).GetProperty("id").GetInt32();
        var grupo = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Cobranzas',false,true,true) RETURNING id");
        var op = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({grupo},'Cobranza cuota',true,true) RETURNING id");
        MovimientoQueUsa(op, moneda);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"/api/currencies/{moneda}")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"/api/currencies/{libre}")).StatusCode);
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM currencies"));

        var cambio = await admin.PutAsJsonAsync($"/api/currencies/{moneda}", new { code = "PES", name = "Peso" });
        Assert.Equal(HttpStatusCode.Conflict, cambio.StatusCode);
        Assert.Contains("en uso", (await Json(cambio)).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM currencies WHERE id={moneda} AND code='ARS'"));
        // El nombre sí se puede corregir; y el código de una moneda sin uso también.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/currencies/{moneda}", new { code = "ARS", name = "Peso argentino" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/currencies/{libre}", new { code = "EUR", name = "Euro" })).StatusCode);
    }

    /// <summary>Decisión 5.7: una cuenta bancaria en uso se inactiva, no se borra (no existe el borrado).</summary>
    [Fact]
    public async Task HU17b_CuentaBancaria_NoSeBorra_SeInactiva()
    {
        var admin = await Admin();
        var cuenta = (await Json(await admin.PostAsJsonAsync("/api/bank-accounts", new { name = "Cuenta Banco A" }))).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"/api/bank-accounts/{cuenta}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/bank-accounts/{cuenta}", new { name = "Cuenta Banco A", isActive = false })).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bank_accounts WHERE id={cuenta} AND NOT is_active"));
    }

    [Fact]
    public async Task HU17b_Configura_Menu_SoloMuestraModulosPermiso()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "menu_test", "Clave-larga-1234");
        await _f.Permisos(admin, id, "caja", true, false);
        await _f.Permisos(admin, id, "informes", false, false);
        var u = await _f.ClienteConSesion("menu_test", "Clave-larga-1234");

        var r = await u.GetAsync("/api/menu");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.False(j.GetProperty("esAdministrador").GetBoolean());
        Assert.Equal(new[] { "caja" }, Nombres(j.GetProperty("modulos"), "moduleCode"));

        // El Administrador cambia los permisos: el menú se rearma con los módulos permitidos, sin volver a iniciar sesión.
        await _f.Permisos(admin, id, "residentes", true, true);
        await _f.Permisos(admin, id, "caja", false, false);
        var modulos = Nombres((await Json(await u.GetAsync("/api/menu"))).GetProperty("modulos"), "moduleCode");
        Assert.Equal(new[] { "residentes" }, modulos);

        Assert.True((await Json(await admin.GetAsync("/api/menu"))).GetProperty("esAdministrador").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/menu")).StatusCode);
    }

    [Fact]
    public async Task HU17b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var rm = await admin.PostAsJsonAsync("/api/currencies", new { code = "EUR", name = "Euro" });
        var jm = await Json(rm);
        Assert.Contains("EUR", jm.GetProperty("mensaje").GetString());
        var moneda = jm.GetProperty("id").GetInt32();

        var rb = await admin.PostAsJsonAsync("/api/bank-accounts", new { name = "Cuenta Banco A" });
        Assert.Equal(HttpStatusCode.Created, rb.StatusCode);
        var jb = await Json(rb);
        Assert.Contains("Cuenta Banco A", jb.GetProperty("mensaje").GetString());
        var cuenta = jb.GetProperty("id").GetInt32();

        var ri = await admin.PutAsJsonAsync($"/api/bank-accounts/{cuenta}", new { name = "Cuenta Banco A", isActive = false });
        Assert.Contains("inactivó", (await Json(ri)).GetProperty("mensaje").GetString());

        var adminId = RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='currencies' AND action='crear' AND record_id={moneda} AND user_id={adminId} AND detail LIKE '%EUR%'"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='bank_accounts' AND action='crear' AND record_id={cuenta} AND user_id={adminId}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='bank_accounts' AND action='inactivar' AND record_id={cuenta} AND detail LIKE '%antes%'"));
    }
}
