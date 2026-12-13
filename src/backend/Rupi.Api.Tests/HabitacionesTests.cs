using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// HU14 (habitaciones y camas): HU14a Gestionar habitaciones y HU14b Consultar camas y disponibilidad.
/// Un test por criterio, con los nombres del plan (docs/testing/Matriz-criterio-caso-de-prueba.csv), contra PostgreSQL real.
/// La residencia, los residentes y sus asignaciones de cama se insertan directo en la base: su ABM es de otras historias
/// (HU12 residencias, HU06b alta de residente). Datos inventados.
/// </summary>
public class HabitacionesTests : IDisposable
{
    private readonly RupiFactory _f;

    public HabitacionesTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private static int Residencia(string nombre = "Residencia demo 1") =>
        RupiFactory.Escalar<int>($"INSERT INTO business_units(name,unit_type,is_active) VALUES ('{nombre}','residencia',true) RETURNING id");

    /// <summary>Residente inventado con asignación de cama (vigente si fin es null).</summary>
    private static void Ocupar(int camaId, string inicio = "2027-03-01", string? fin = null)
    {
        var r = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Residente','Demo',300.00,true) RETURNING id");
        var f = fin is null ? "NULL" : $"'{fin}'";
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({r},{camaId},'{inicio}',{f}) RETURNING id");
    }

    private static int Cama(int habitacionId, string numero) =>
        RupiFactory.Escalar<int>($"SELECT id FROM beds WHERE room_id={habitacionId} AND number='{numero}'");

    private static int CamasActivas(int habitacionId) =>
        RupiFactory.Escalar<int>($"SELECT count(*) FROM beds WHERE room_id={habitacionId} AND is_active");

    private static async Task<int> CrearHabitacion(HttpClient c, int unidad, string numero, string tipo, string? genero, int camas)
    {
        var r = await c.PostAsJsonAsync("/api/rooms", new { businessUnitId = unidad, number = numero, roomType = tipo, gender = genero, bedCount = camas });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static Task<HttpResponseMessage> Modificar(HttpClient c, int id, string numero, string tipo, string? genero, int camas) =>
        c.PutAsJsonAsync($"/api/rooms/{id}", new { number = numero, roomType = tipo, gender = genero, bedCount = camas });

    // ---- HU14a Gestionar habitaciones
    [Fact]
    public async Task HU14a_CreaModificaHabitacionSus_Administrador_QuedaGuardada()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var id = await CrearHabitacion(admin, unidad, "H1", "doble", "femenino", 2);

        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM rooms WHERE id={id} AND business_unit_id={unidad} AND number='H1' AND room_type='doble' AND gender='femenino'"));
        Assert.Equal(2, CamasActivas(id));

        var r = await Modificar(admin, id, "H1B", "doble", "masculino", 2);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM rooms WHERE id={id} AND number='H1B' AND room_type='doble' AND gender='masculino'"));
        Assert.Equal(2, CamasActivas(id));
    }

    [Fact]
    public async Task HU14a_Guarda_HabitacionCuadruplePasaTriple_CamaSobranteDeshabilitaSin()
    {
        var admin = await Admin();
        var id = await CrearHabitacion(admin, Residencia(), "H2", "cuádruple", "femenino", 4);
        Ocupar(Cama(id, "C1"));
        Ocupar(Cama(id, "C4"), "2026-03-01", "2026-11-30"); // historial: la cama sobrante tuvo un residente que ya se fue (fecha pasada)

        var r = await Modificar(admin, id, "H2", "triple", "femenino", 3);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var c4 = Cama(id, "C4");
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM beds WHERE id={c4} AND NOT is_active"));
        Assert.Equal(4, RupiFactory.Escalar<int>($"SELECT count(*) FROM beds WHERE room_id={id}")); // no se borra ninguna cama
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={c4}")); // conserva su historial
    }

    [Fact]
    public async Task HU14a_IntentaDeshabilitar_CamaResidente_Rechaza()
    {
        var admin = await Admin();
        var id = await CrearHabitacion(admin, Residencia(), "H1", "doble", "femenino", 2);
        var ocupada = Cama(id, "C2");
        Ocupar(ocupada);

        var r = await admin.PostAsync($"/api/beds/{ocupada}/deactivate", null);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("cama está ocupada", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM beds WHERE id={ocupada} AND is_active"));

        // Control: la cama libre sí se puede deshabilitar.
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/beds/{Cama(id, "C1")}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task HU14a_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var adminId = RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");

        var alta = await admin.PostAsJsonAsync("/api/rooms", new { businessUnitId = unidad, number = "H7", roomType = "cuádruple", gender = "femenino", bedCount = 4 });
        var ja = await alta.Content.ReadFromJsonAsync<JsonElement>();
        var id = ja.GetProperty("id").GetInt32();
        Assert.Contains("Se creó la habitación H7 con 4 camas", ja.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='rooms' AND action='crear' AND record_id={id} AND user_id={adminId} AND business_unit_id={unidad} AND detail LIKE '%H7%'"));

        var cambio = await Modificar(admin, id, "H7", "triple", "femenino", 3);
        Assert.Contains("C4", (await cambio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='rooms' AND action='modificar' AND record_id={id} AND user_id={adminId} AND detail LIKE '%triple%'"));

        var c3 = Cama(id, "C3");
        var baja = await admin.PostAsync($"/api/beds/{c3}/deactivate", null);
        Assert.Contains("Se deshabilitó la cama C3", (await baja.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='beds' AND action='inactivar' AND record_id={c3} AND user_id={adminId} AND business_unit_id={unidad}"));
    }

    [Fact]
    public async Task HU14a_IntentaQuitarEsaCama_HabitacionCamaOcupada_RechazaMensajeCamaEsta()
    {
        var admin = await Admin();
        var id = await CrearHabitacion(admin, Residencia(), "H2", "cuádruple", "femenino", 4);
        Ocupar(Cama(id, "C4")); // la cama que sobraría al pasar a triple está ocupada

        var r = await Modificar(admin, id, "H2", "triple", "femenino", 3);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("cama está ocupada", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        Assert.Equal(4, CamasActivas(id));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM rooms WHERE id={id} AND room_type='cuádruple'")); // no cambió nada
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='rooms' AND action='modificar'"));
    }

    [Fact]
    public async Task HU14a_PasaTriple_HabitacionCuadrupleSinCamas_Queda3Camas()
    {
        var admin = await Admin();
        var id = await CrearHabitacion(admin, Residencia(), "H2", "cuádruple", "femenino", 4);

        var r = await Modificar(admin, id, "H2", "triple", "femenino", 3);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(3, CamasActivas(id));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM rooms WHERE id={id} AND room_type='triple'"));
    }

    /// <summary>
    /// Complementario (no es un criterio de la matriz), hallazgo de QA en #31: deshabilitar una cama y modificar su habitación
    /// a la vez. Antes, DeshabilitarCama bloqueaba la cama y después (al auditar, por la FK de audit_log) pedía la residencia,
    /// mientras Modificar bloqueaba la residencia y esperaba la cama: PostgreSQL cortaba uno por deadlock y respondía 500.
    /// El orden se fija con una traba del test sobre audit_log (deja leer, no deja insertar), así no depende de la suerte.
    /// </summary>
    [Fact]
    public async Task HU14a_DeshabilitarCamaYModificarHabitacionALaVez_AmbosTerminanSin500()
    {
        var admin = await Admin();
        var id = await CrearHabitacion(admin, Residencia(), "H1", "doble", "femenino", 2);
        var c1 = Cama(id, "C1");

        await using var traba = new NpgsqlConnection(RupiFactory.Conexion);
        await traba.OpenAsync();
        await using var tx = await traba.BeginTransactionAsync();
        await new NpgsqlCommand("LOCK TABLE audit_log IN EXCLUSIVE MODE", traba, tx).ExecuteNonQueryAsync();

        var baja = admin.PostAsync($"/api/beds/{c1}/deactivate", null);
        await EsperarPedidosTrabados(1); // la baja de la cama espera para auditar
        var cambio = Modificar(admin, id, "H1B", "doble", "femenino", 1);
        await EsperarPedidosTrabados(2); // la modificación espera a la baja
        await tx.RollbackAsync();

        var rs = await Task.WhenAll(baja, cambio);
        Assert.Equal(HttpStatusCode.OK, rs[0].StatusCode);
        Assert.Equal(HttpStatusCode.OK, rs[1].StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM beds WHERE id={c1} AND NOT is_active"));
        Assert.Equal(1, CamasActivas(id));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM rooms WHERE id={id} AND number='H1B'"));
    }

    /// <summary>
    /// Complementario (no es un criterio de la matriz), hallazgo de QA en #31: si otro cambio sobre la habitación se confirma
    /// mientras Modificar espera el bloqueo de la residencia, el "antes" auditado es el vigente y no el leído antes de esperar.
    /// </summary>
    [Fact]
    public async Task HU14a_ModificaMientrasOtroCambioSeConfirma_AuditaElAntesVigente()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var id = await CrearHabitacion(admin, unidad, "H1", "doble", "femenino", 2);

        await using var otro = new NpgsqlConnection(RupiFactory.Conexion);
        await otro.OpenAsync();
        await using var tx = await otro.BeginTransactionAsync();
        await new NpgsqlCommand($"SELECT id FROM business_units WHERE id = {unidad} FOR UPDATE", otro, tx).ExecuteNonQueryAsync();

        var cambio = Modificar(admin, id, "H3", "doble", "femenino", 2);
        await EsperarPedidosTrabados(1); // la modificación espera el bloqueo de la residencia
        await new NpgsqlCommand($"UPDATE rooms SET number = 'H2' WHERE id = {id}", otro, tx).ExecuteNonQueryAsync();
        await tx.CommitAsync();

        var r = await cambio;
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='rooms' AND action='modificar' AND record_id={id} AND detail LIKE '%\"antes\":{{\"number\":\"H2\"%'"));
    }

    /// <summary>Espera (hasta 15 s) a que haya al menos n conexiones de esta base esperando un bloqueo.</summary>
    private static async Task EsperarPedidosTrabados(int n)
    {
        for (var i = 0; i < 300; i++)
        {
            if (RupiFactory.Escalar<long>("SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'") >= n) return;
            await Task.Delay(50);
        }
        throw new TimeoutException($"No se llegó a {n} pedidos esperando un bloqueo");
    }

    /// <summary>Complementario (no es un criterio de la matriz): validación en el backend y número repetido en la residencia.</summary>
    [Fact]
    public async Task HU14a_Guarda_DatosInvalidosONumeroRepetido_Rechaza()
    {
        var admin = await Admin();
        var unidad = Residencia();
        await CrearHabitacion(admin, unidad, "H1", "doble", "femenino", 2);

        var vacio = await admin.PostAsJsonAsync("/api/rooms", new { businessUnitId = unidad, number = "", roomType = "doble", bedCount = 2 });
        var sinCamas = await admin.PostAsJsonAsync("/api/rooms", new { businessUnitId = unidad, number = "H9", roomType = "doble", bedCount = 0 });
        var repetido = await admin.PostAsJsonAsync("/api/rooms", new { businessUnitId = unidad, number = "H1", roomType = "triple", bedCount = 3 });
        var sinUnidad = await admin.PostAsJsonAsync("/api/rooms", new { businessUnitId = 9999, number = "H5", roomType = "doble", bedCount = 2 });

        Assert.Equal(HttpStatusCode.BadRequest, vacio.StatusCode);
        // Cada error señala su campo con el nombre del JSON del pedido (la pantalla lo muestra junto al campo).
        Assert.Contains("number", CamposConError(await vacio.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, sinCamas.StatusCode);
        Assert.Contains("bedCount", CamposConError(await sinCamas.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, sinUnidad.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM rooms"));
    }

    private static List<string?> CamposConError(JsonElement j) =>
        j.GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

    // ---- HU14b Consultar camas y disponibilidad
    [Fact]
    public async Task HU14b_ConsultanCamas_Residencia_VeDisponibilidadSegunGenero()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var h1 = await CrearHabitacion(admin, unidad, "H1", "doble", "femenino", 2);
        var h2 = await CrearHabitacion(admin, unidad, "H2", "cuádruple", "masculino", 4);
        Ocupar(Cama(h1, "C1"));
        Ocupar(Cama(h2, "C1"));
        Ocupar(Cama(h2, "C2"));
        Ocupar(Cama(h2, "C3"), "2026-03-01", "2026-11-30"); // asignación terminada (fecha pasada): la cama está libre
        await admin.PostAsync($"/api/beds/{Cama(h2, "C4")}/deactivate", null); // deshabilitada: no se cuenta

        var r = await admin.GetAsync($"/api/beds/availability?unitId={unidad}");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(j.GetProperty("vacio").GetBoolean());
        var resumen = j.GetProperty("resumen").EnumerateArray().ToList();
        Assert.Equal(2, resumen.Count);
        var fem = resumen.Single(x => x.GetProperty("genero").GetString() == "femenino");
        Assert.Equal("doble", fem.GetProperty("tipoHabitacion").GetString());
        Assert.Equal((2, 1, 1), (fem.GetProperty("camas").GetInt32(), fem.GetProperty("libres").GetInt32(), fem.GetProperty("ocupadas").GetInt32()));
        var mas = resumen.Single(x => x.GetProperty("genero").GetString() == "masculino");
        Assert.Equal("cuádruple", mas.GetProperty("tipoHabitacion").GetString());
        Assert.Equal((3, 1, 2), (mas.GetProperty("camas").GetInt32(), mas.GetProperty("libres").GetInt32(), mas.GetProperty("ocupadas").GetInt32()));

        var camasH1 = j.GetProperty("habitaciones").EnumerateArray().Single(h => h.GetProperty("id").GetInt32() == h1).GetProperty("camas").EnumerateArray().ToList();
        Assert.Equal("ocupada", camasH1.Single(c => c.GetProperty("numero").GetString() == "C1").GetProperty("estado").GetString());
        Assert.Equal("libre", camasH1.Single(c => c.GetProperty("numero").GetString() == "C2").GetProperty("estado").GetString());
    }

    [Fact]
    public async Task HU14b_Consulta_Periodo_MuestraPorcentajeOcupacionResidencia()
    {
        var admin = await Admin();
        var a = Residencia("Residencia demo A");
        var b = Residencia("Residencia demo B");
        var a1 = await CrearHabitacion(admin, a, "H1", "cuádruple", "femenino", 4);
        var a2 = await CrearHabitacion(admin, a, "H2", "cuádruple", "femenino", 4);
        var b1 = await CrearHabitacion(admin, b, "H1", "cuádruple", "masculino", 4);
        foreach (var n in new[] { "C1", "C2", "C3", "C4" }) Ocupar(Cama(a1, n));
        foreach (var n in new[] { "C1", "C2" }) Ocupar(Cama(a2, n)); // A: 8 camas, 6 ocupadas = 75 %
        Ocupar(Cama(b1, "C1"));
        Ocupar(Cama(b1, "C2"), "2026-03-01", "2026-12-31"); // terminó antes del período: no cuenta. B: 4 camas, 1 ocupada = 25 %

        var r = await admin.GetAsync("/api/beds/occupancy?from=2027-03-01&to=2027-03-31");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var filas = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("residencias").EnumerateArray().ToList();
        var fa = filas.Single(x => x.GetProperty("id").GetInt32() == a);
        var fb = filas.Single(x => x.GetProperty("id").GetInt32() == b);
        Assert.Equal((8, 6, 75.00m), (fa.GetProperty("camas").GetInt32(), fa.GetProperty("ocupadas").GetInt32(), fa.GetProperty("porcentaje").GetDecimal()));
        Assert.Equal((4, 1, 25.00m), (fb.GetProperty("camas").GetInt32(), fb.GetProperty("ocupadas").GetInt32(), fb.GetProperty("porcentaje").GetDecimal()));

        // Período al revés: se rechaza.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/beds/occupancy?from=2027-03-31&to=2027-03-01")).StatusCode);
    }

    [Fact]
    public async Task HU14b_Consulta_ResidenciaSinCamas_MuestraEstadoVacio()
    {
        var admin = await Admin();
        var unidad = Residencia("Residencia demo vacía");

        var r = await admin.GetAsync($"/api/beds/availability?unitId={unidad}");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(j.GetProperty("vacio").GetBoolean());
        Assert.Contains("no tiene camas", j.GetProperty("mensaje").GetString());
        Assert.Empty(j.GetProperty("habitaciones").EnumerateArray());
        Assert.Empty(j.GetProperty("resumen").EnumerateArray());
    }

    /// <summary>
    /// Complementario (no es un criterio de la matriz), hallazgo de QA en #31 (segunda revisión): si se deshabilitan todas las
    /// camas de una residencia, sus habitaciones tienen que seguir en la consulta para poder editarlas (y no dar 409 al
    /// crear otra con el mismo número). Sigue siendo el estado vacío de HU14b CA3 (no hay camas), pero con las habitaciones.
    /// </summary>
    [Fact]
    public async Task HU14b_Consulta_TodasLasCamasDeshabilitadas_EstadoVacioConHabitaciones()
    {
        var admin = await Admin();
        var unidad = Residencia("Residencia demo sin camas activas");
        var id = await CrearHabitacion(admin, unidad, "H1", "individual", "femenino", 1);
        var baja = await admin.PostAsync($"/api/beds/{Cama(id, "C1")}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, baja.StatusCode);

        var r = await admin.GetAsync($"/api/beds/availability?unitId={unidad}");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(j.GetProperty("vacio").GetBoolean());
        Assert.Contains("no tiene camas", j.GetProperty("mensaje").GetString());
        Assert.Empty(j.GetProperty("resumen").EnumerateArray());
        var h = Assert.Single(j.GetProperty("habitaciones").EnumerateArray());
        Assert.Equal(id, h.GetProperty("id").GetInt32());
        Assert.Equal("H1", h.GetProperty("numero").GetString());
        Assert.Empty(h.GetProperty("camas").EnumerateArray());
    }

    [Fact]
    public async Task HU14b_Consulta_UsuarioSinPermisoVer_Rechaza()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var sin = await _f.CrearUsuario(admin, "sincamas_test", "Sincamas-test-1");
        await _f.Permisos(admin, sin, "caja", true, true); // tiene otro módulo, no habitaciones
        var lector = await _f.CrearUsuario(admin, "vercamas_test", "Vercamas-test-1");
        await _f.Permisos(admin, lector, "habitaciones", true, false);
        var uSin = await _f.ClienteConSesion("sincamas_test", "Sincamas-test-1");
        var uVer = await _f.ClienteConSesion("vercamas_test", "Vercamas-test-1");

        Assert.Equal(HttpStatusCode.Forbidden, (await uSin.GetAsync($"/api/beds/availability?unitId={unidad}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uSin.GetAsync("/api/beds/occupancy?from=2027-03-01&to=2027-03-31")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync($"/api/beds/availability?unitId={unidad}")).StatusCode);

        // Con "ver" consulta, pero no modifica (el backend lo rechaza aunque no pase por la interfaz).
        Assert.Equal(HttpStatusCode.OK, (await uVer.GetAsync($"/api/beds/availability?unitId={unidad}")).StatusCode);
        var alta = await uVer.PostAsJsonAsync("/api/rooms", new { businessUnitId = unidad, number = "H1", roomType = "doble", bedCount = 2 });
        Assert.Equal(HttpStatusCode.Forbidden, alta.StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM rooms"));
    }
}
