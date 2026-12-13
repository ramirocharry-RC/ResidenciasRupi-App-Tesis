using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU12a (crear unidad de negocio) y HU12b (inactivar residencia conservando historial):
/// un test por criterio, con los nombres del plan (docs/testing). API real contra PostgreSQL real; datos inventados.</summary>
public class ResidenciasTests : IDisposable
{
    private readonly RupiFactory _f;

    public ResidenciasTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private static async Task<int> CrearUnidad(HttpClient admin, string nombre, string tipo = "residencia")
    {
        var r = await admin.PostAsJsonAsync("/api/business-units", new { name = nombre, unitType = tipo });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task<List<JsonElement>> Selector(HttpClient c, string consulta = "")
    {
        var r = await c.GetAsync("/api/business-units" + consulta);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray().ToList();
    }

    // ---- Paginación (regla del PR 29: 20 por defecto, tope 100, página inválida = 400)
    [Fact]
    public async Task Robustez_ListadoUnidades_BuscaEnElServidorYTomaLosComodinesComoTexto()
    {
        var admin = await Admin();
        for (var i = 1; i <= 22; i++) await CrearUnidad(admin, $"Sede buscable {i:00}");
        await CrearUnidad(admin, "Kiosco aparte", "kiosco");
        var p1 = await admin.GetFromJsonAsync<JsonElement>("/api/business-units?buscar=SEDE%20BUSC");
        Assert.Equal(22, p1.GetProperty("total").GetInt32());
        Assert.Equal(20, p1.GetProperty("items").GetArrayLength());
        Assert.Equal(2, (await admin.GetFromJsonAsync<JsonElement>("/api/business-units?buscar=sede%20buscable&pagina=2")).GetProperty("items").GetArrayLength());
        Assert.Equal(1, (await admin.GetFromJsonAsync<JsonElement>("/api/business-units?buscar=aparte")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>("/api/business-units?buscar=%25")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>("/api/business-units?buscar=_")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Robustez_ListadoUnidades_PaginaConTotalYTopeDe100()
    {
        var admin = await Admin();
        for (var i = 1; i <= 3; i++) await CrearUnidad(admin, $"Unidad pag {i}");
        var dos = await (await admin.GetAsync("/api/business-units?tamano=2")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, dos.GetProperty("items").GetArrayLength());
        Assert.Equal(3, dos.GetProperty("total").GetInt32());
        Assert.Equal(2, dos.GetProperty("tamano").GetInt32());
        var tope = await (await admin.GetAsync("/api/business-units?tamano=100000")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(100, tope.GetProperty("tamano").GetInt32());
        var porDefecto = await (await admin.GetAsync("/api/business-units")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(20, porDefecto.GetProperty("tamano").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/business-units?pagina=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/business-units?pagina=abc")).StatusCode);
    }

    /// <summary>Habitación con camas en la unidad (directo en la base: el ABM de habitaciones es otra historia).</summary>
    private static int[] Camas(int unidadId, int cantidad)
    {
        var hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({unidadId},'H1','doble','femenino') RETURNING id");
        return Enumerable.Range(1, cantidad)
            .Select(i => RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({hab},'C{i}',true) RETURNING id"))
            .ToArray();
    }

    /// <summary>Residente inventado asignado a una cama (directo en la base: el ABM de residentes es otra historia).
    /// Con fin de asignación es histórico; sin fin, la asignación está vigente.</summary>
    private static int Residente(int camaId, string apellido, bool activo, string? fin)
    {
        var id = RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Residente','{apellido}',300.00,{activo}) RETURNING id");
        var finSql = fin is null ? "NULL" : $"'{fin}'";
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({id},{camaId},'2026-03-01',{finSql}) RETURNING id");
        return id;
    }

    // ---- HU12a Crear unidad de negocio
    [Fact]
    public async Task HU12a_CreaResidenciaKioscoNombre_Administrador_QuedaActivaSelectores()
    {
        var admin = await Admin();
        var residencia = await CrearUnidad(admin, "Residencia demo 1", "residencia");
        var kiosco = await CrearUnidad(admin, "Kiosco demo", "kiosco");

        var lista = await Selector(admin);
        var r = Assert.Single(lista, u => u.GetProperty("id").GetInt32() == residencia);
        Assert.Equal("Residencia demo 1", r.GetProperty("name").GetString());
        Assert.Equal("residencia", r.GetProperty("unitType").GetString());
        Assert.True(r.GetProperty("isActive").GetBoolean());
        var k = Assert.Single(lista, u => u.GetProperty("id").GetInt32() == kiosco);
        Assert.Equal("kiosco", k.GetProperty("unitType").GetString());
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM business_units WHERE is_active"));
    }

    [Fact]
    public async Task HU12a_Guarda_NombreRepetido_Rechaza()
    {
        var admin = await Admin();
        await CrearUnidad(admin, "Residencia demo 1");

        var igual = await admin.PostAsJsonAsync("/api/business-units", new { name = "Residencia demo 1", unitType = "residencia" });
        var mayusculasYEspacios = await admin.PostAsJsonAsync("/api/business-units", new { name = "  RESIDENCIA demo 1 ", unitType = "kiosco" });

        Assert.Equal(HttpStatusCode.Conflict, igual.StatusCode);
        Assert.Contains("ya existe", (await igual.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(HttpStatusCode.Conflict, mayusculasYEspacios.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM business_units"));
    }

    [Fact]
    public async Task HU12a_Guarda_TipoNoValido_SenalaCampo()
    {
        var admin = await Admin();

        var tipoInvalido = await admin.PostAsJsonAsync("/api/business-units", new { name = "Hotel demo", unitType = "hotel" });
        var sinTipo = await admin.PostAsJsonAsync("/api/business-units", new { name = "Sin tipo demo" });
        var nombreVacio = await admin.PostAsJsonAsync("/api/business-units", new { name = "", unitType = "residencia" });

        Assert.Equal(HttpStatusCode.BadRequest, tipoInvalido.StatusCode);
        Assert.Contains("unitType", Campos(await tipoInvalido.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, sinTipo.StatusCode);
        Assert.Contains("unitType", Campos(await sinTipo.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, nombreVacio.StatusCode);
        Assert.Contains("name", Campos(await nombreVacio.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM business_units"));
    }

    private static List<string?> Campos(JsonElement j) =>
        j.GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

    [Fact]
    public async Task HU12a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/business-units", new { name = "Residencia cartel", unitType = "residencia" });
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        var id = j.GetProperty("id").GetInt32();

        Assert.Contains("Residencia cartel", j.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log a JOIN users u ON u.id=a.user_id WHERE u.user_name='{RupiFactory.AdminUser}' " +
            $"AND a.action='crear' AND a.table_name='business_units' AND a.record_id={id} AND a.business_unit_id={id} " +
            "AND a.detail LIKE '%Residencia cartel%' AND a.action_at IS NOT NULL"));
    }

    // ---- HU12b Inactivar residencia conservando historial
    [Fact]
    public async Task HU12b_Inactiva_ResidenciaSinResidentesActivos_DejaAparecerCamasConserva()
    {
        var admin = await Admin();
        var id = await CrearUnidad(admin, "Residencia demo historica");
        var camas = Camas(id, 2);
        // Dos residentes históricos (asignación terminada): uno ya dado de baja y otro activo que se mudó.
        Residente(camas[0], "Historico Uno", activo: false, fin: "2026-06-30");
        Residente(camas[1], "Historico Dos", activo: true, fin: "2026-07-31");

        var r = await admin.PostAsync($"/api/business-units/{id}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.DoesNotContain(await Selector(admin), u => u.GetProperty("id").GetInt32() == id);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM business_units WHERE id={id} AND NOT is_active"));
        // Conserva su historial: habitaciones, camas y asignaciones siguen en la base.
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM rooms WHERE business_unit_id={id}"));
        Assert.Equal(2, RupiFactory.Escalar<int>($"SELECT count(*) FROM beds b JOIN rooms h ON h.id=b.room_id WHERE h.business_unit_id={id}"));
        Assert.Equal(2, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments a JOIN beds b ON b.id=a.bed_id JOIN rooms h ON h.id=b.room_id WHERE h.business_unit_id={id}"));
    }

    [Fact]
    public async Task HU12b_IntentaInactivar_ResidenciaResidentesActivos_AvisaNoInactiva()
    {
        var admin = await Admin();
        var id = await CrearUnidad(admin, "Residencia demo ocupada");
        var camas = Camas(id, 3);
        Residente(camas[0], "Activo Uno", activo: true, fin: null);
        Residente(camas[1], "Activo Dos", activo: true, fin: null);
        Residente(camas[2], "Historico", activo: false, fin: "2026-06-30");

        var r = await admin.PostAsync($"/api/business-units/{id}/deactivate", null);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("2 residentes activos", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM business_units WHERE id={id} AND is_active"));
        Assert.Contains(await Selector(admin), u => u.GetProperty("id").GetInt32() == id);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE action='inactivar'"));
    }

    [Fact]
    public async Task HU12b_ConsultanInformesHistoricos_ResidenciaInactiva_SusDatosSiguenVisibles()
    {
        // Límite: todavía no hay informes (vistas SQL) en el sistema. Se prueba lo que la spec permite hoy:
        // la residencia inactiva sigue consultable por id y en la lista completa, y sus movimientos siguen en la base.
        var admin = await Admin();
        var id = await CrearUnidad(admin, "Residencia demo cerrada");
        var grupo = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Cobranzas',false,true,true) RETURNING id");
        var op = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({grupo},'Cobranza cuota',true,true) RETURNING id");
        var moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,is_income,channel,amount,receipt_number,is_voided) VALUES ({id},{op},{moneda},'2026-05-05',false,'efectivo',300.00,'15',false) RETURNING id");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/business-units/{id}/deactivate", null)).StatusCode);

        var porId = await admin.GetAsync($"/api/business-units/{id}");
        Assert.Equal(HttpStatusCode.OK, porId.StatusCode);
        var j = await porId.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Residencia demo cerrada", j.GetProperty("name").GetString());
        Assert.False(j.GetProperty("isActive").GetBoolean());

        Assert.Contains(await Selector(admin, "?incluirInactivas=true"), u => u.GetProperty("id").GetInt32() == id);
        Assert.Equal(300.00m, RupiFactory.Escalar<decimal>($"SELECT sum(amount) FROM cash_movements WHERE business_unit_id={id}"));
    }

    [Fact]
    public async Task HU12b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var id = await CrearUnidad(admin, "Residencia demo cartel");

        var r = await admin.PostAsync($"/api/business-units/{id}/deactivate", null);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var mensaje = j.GetProperty("mensaje").GetString();
        Assert.Contains("inactivó", mensaje);
        Assert.Contains("Residencia demo cartel", mensaje);
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log a JOIN users u ON u.id=a.user_id WHERE u.user_name='{RupiFactory.AdminUser}' " +
            $"AND a.action='inactivar' AND a.table_name='business_units' AND a.record_id={id} AND a.business_unit_id={id} " +
            "AND a.detail LIKE '%is_active%'"));
    }

    // ---- Control de acceso en el backend (RNF02, D5 de la DoD): extra, no está en la matriz
    [Fact]
    public async Task HU12_ModificaResidencias_UsuarioSinPermisoModificar_BackendRechaza()
    {
        var admin = await Admin();
        var id = await CrearUnidad(admin, "Residencia demo permisos");
        var lectorId = await _f.CrearUsuario(admin, "lector_res", "Lector-res-123");
        await _f.Permisos(admin, lectorId, "residencias", true, false);
        await _f.CrearUsuario(admin, "nada_res", "Nada-res-1234");
        var lector = await _f.ClienteConSesion("lector_res", "Lector-res-123");
        var nada = await _f.ClienteConSesion("nada_res", "Nada-res-1234");

        Assert.Equal(HttpStatusCode.OK, (await lector.GetAsync("/api/business-units")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lector.PostAsJsonAsync("/api/business-units", new { name = "Otra demo", unitType = "kiosco" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lector.PostAsync($"/api/business-units/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nada.GetAsync("/api/business-units")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nada.GetAsync($"/api/business-units/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/business-units")).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM business_units"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM business_units WHERE id={id} AND is_active"));
    }
}
