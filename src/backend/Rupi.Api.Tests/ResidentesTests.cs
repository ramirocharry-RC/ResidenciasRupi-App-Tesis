using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// HU06b Alta de residente con cama. Un test por criterio, con los nombres del plan
/// (docs/testing/Matriz-criterio-caso-de-prueba.csv), contra la API y PostgreSQL reales.
/// La residencia, la habitación y las camas se insertan directo en la base (su ABM es HU12 y HU14).
/// Datos inventados (spec, sección 6: Residente Demo, cuota 300,00, cama H2-C1 libre).
/// </summary>
public class ResidentesTests : IDisposable
{
    private readonly RupiFactory _f;

    public ResidentesTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private static int Residencia(string nombre = "Residencia demo 1", bool activa = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO business_units(name,unit_type,is_active) VALUES ('{nombre}','residencia',{activa}) RETURNING id");

    private static int Habitacion(int unidad, string numero = "H2", string tipo = "cuádruple", string genero = "femenino") =>
        RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({unidad},'{numero}','{tipo}','{genero}') RETURNING id");

    private static int Cama(int habitacion, string numero, bool activa = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({habitacion},'{numero}',{activa}) RETURNING id");

    /// <summary>Otro residente inventado que ya ocupa la cama (asignación vigente, end_date nulo).</summary>
    private static void Ocupar(int cama)
    {
        var r = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Residente','Ocupante',300.00,true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({r},{cama},'2027-03-01',NULL) RETURNING id");
    }

    private static object Ficha(int cama, string? nombre = "Residente", string? apellido = "Demo", decimal? cuota = 300.00m,
        string? documento = "DOC-TEST-9", string? telefono = "351 555-0101", string? email = "residente.demo@example.com", string? inicio = "2027-03-01") =>
        new { firstName = nombre, lastName = apellido, documentNumber = documento, phone = telefono, email, monthlyFeeAmount = cuota, bedId = cama, startDate = inicio };

    private static int Residentes() => RupiFactory.Escalar<int>("SELECT count(*) FROM residents");

    private static async Task<string?> Mensaje(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString();

    private static List<string?> Campos(JsonElement j) =>
        j.GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

    // CA1 [normal]: datos personales y valor de cuota, habitación y cama libres → queda activo y la cama ocupada.
    [Fact]
    public async Task HU06b_DaAltaHabitacionCama_DatosPersonalesValorCuota_QuedaActivoCamaOcupada()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var h2 = Habitacion(unidad);
        var c1 = Cama(h2, "C1");
        Cama(h2, "C2");

        var r = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, cuota: 300.50m));

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal(1, RupiFactory.Escalar<int>($@"SELECT count(*) FROM residents WHERE id={id} AND is_active
            AND first_name='Residente' AND last_name='Demo' AND document_number='DOC-TEST-9' AND phone='351 555-0101'
            AND email='residente.demo@example.com'"));
        Assert.Equal(300.50m, RupiFactory.Escalar<decimal>($"SELECT monthly_fee_amount FROM residents WHERE id={id}")); // decimal exacto
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE resident_id={id} AND bed_id={c1} AND start_date='2027-03-01' AND end_date IS NULL"));

        // La cama queda ocupada también para la consulta de camas (HU14b).
        var disp = await (await admin.GetAsync($"/api/beds/availability?unitId={unidad}")).Content.ReadFromJsonAsync<JsonElement>();
        var camas = disp.GetProperty("habitaciones").EnumerateArray().Single().GetProperty("camas").EnumerateArray().ToList();
        Assert.Equal("ocupada", camas.Single(c => c.GetProperty("id").GetInt32() == c1).GetProperty("estado").GetString());
        Assert.Equal("libre", camas.Single(c => c.GetProperty("numero").GetString() == "C2").GetProperty("estado").GetString());
    }

    // CA2 [error]: cama ocupada → se rechaza y no queda nada a medias.
    [Fact]
    public async Task HU06b_IntentaAsignar_CamaOcupada_Rechaza()
    {
        var admin = await Admin();
        var c1 = Cama(Habitacion(Residencia()), "C1");
        Ocupar(c1);

        var r = await admin.PostAsJsonAsync("/api/residents", Ficha(c1));

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("Esa cama está ocupada", await Mensaje(r));
        Assert.Equal(1, Residentes()); // solo el ocupante: el residente nuevo no se creó
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={c1}"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='residents'"));
    }

    // CA3 [borde]: campo obligatorio vacío → se señala el campo.
    [Fact]
    public async Task HU06b_Guarda_CampoObligatorioVacio_SenalaCampo()
    {
        var admin = await Admin();
        var c1 = Cama(Habitacion(Residencia()), "C1");

        var sinNombre = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, nombre: ""));
        var sinApellido = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, apellido: "   "));
        var sinCuota = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, cuota: null));
        var sinCama = await admin.PostAsJsonAsync("/api/residents", new { firstName = "Residente", lastName = "Demo", monthlyFeeAmount = 300.00m, startDate = "2027-03-01" });
        var sinFecha = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, inicio: null));
        var emailMal = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, email: "no-es-un-email"));

        Assert.Equal(HttpStatusCode.BadRequest, sinNombre.StatusCode);
        Assert.Contains("firstName", Campos(await sinNombre.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, sinApellido.StatusCode);
        Assert.Contains("lastName", Campos(await sinApellido.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, sinCuota.StatusCode);
        Assert.Contains("monthlyFeeAmount", Campos(await sinCuota.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, sinCama.StatusCode);
        Assert.Contains("bedId", Campos(await sinCama.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(HttpStatusCode.BadRequest, sinFecha.StatusCode);
        Assert.Contains("startDate", Campos(await sinFecha.Content.ReadFromJsonAsync<JsonElement>()));
        // Opcional, pero si se carga debe tener formato válido.
        Assert.Equal(HttpStatusCode.BadRequest, emailMal.StatusCode);
        Assert.Contains("email", Campos(await emailMal.Content.ReadFromJsonAsync<JsonElement>()));

        Assert.Equal(0, Residentes());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM bed_assignments"));

        // Control: con los opcionales vacíos el alta se acepta.
        var minima = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, documento: null, telefono: null, email: null));
        Assert.Equal(HttpStatusCode.Created, minima.StatusCode);
    }

    // CA4 [normal]: el alta muestra el cartel con lo realizado y deja una fila en audit_log con usuario, fecha y detalle.
    [Fact]
    public async Task HU06b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var c1 = Cama(Habitacion(unidad), "C1");
        var adminId = RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");

        var r = await admin.PostAsJsonAsync("/api/residents", Ficha(c1));

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        var id = j.GetProperty("id").GetInt32();
        var mensaje = j.GetProperty("mensaje").GetString();
        Assert.Contains("Se dio de alta a Residente Demo", mensaje);
        Assert.Contains("cama C1", mensaje);
        Assert.Contains("habitación H2", mensaje);
        Assert.Equal(1, RupiFactory.Escalar<int>($@"SELECT count(*) FROM audit_log WHERE table_name='residents' AND action='crear'
            AND record_id={id} AND user_id={adminId} AND business_unit_id={unidad} AND action_at IS NOT NULL
            AND detail LIKE '%Demo%' AND detail LIKE '%C1%' AND detail LIKE '%2027-03-01%'"));
    }

    // CA5 [borde]: el listado de camas del alta no muestra las ocupadas; si se envía igual una ocupada, "Esa cama está ocupada".
    [Fact]
    public async Task HU06b_AbreListadoCamas_AltaResidente_CamasOcupadasNoAparecen()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var h2 = Habitacion(unidad);
        var libre = Cama(h2, "C1");
        var ocupada = Cama(h2, "C2");
        var deshabilitada = Cama(h2, "C3", activa: false);
        Ocupar(ocupada);

        var r = await admin.GetAsync($"/api/residents/available-beds?unitId={unidad}");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var ids = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("camas").EnumerateArray()
            .Select(c => c.GetProperty("id").GetInt32()).ToList();
        Assert.Contains(libre, ids);
        Assert.DoesNotContain(ocupada, ids);
        Assert.DoesNotContain(deshabilitada, ids);

        var igual = await admin.PostAsJsonAsync("/api/residents", Ficha(ocupada));
        Assert.Equal(HttpStatusCode.Conflict, igual.StatusCode);
        Assert.Contains("Esa cama está ocupada", await Mensaje(igual));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={ocupada}"));
    }

    // ---- Complementarios (no son criterios de la matriz)

    /// <summary>HU14, decisión de concurrencia: la asignación bloquea la cama (FOR UPDATE) y verifica que esté activa.</summary>
    [Fact]
    public async Task HU06b_IntentaAsignar_CamaDeshabilitadaOResidenciaInactiva_Rechaza()
    {
        var admin = await Admin();
        var deshabilitada = Cama(Habitacion(Residencia()), "C1", activa: false);
        var deCerrada = Cama(Habitacion(Residencia("Residencia demo cerrada", activa: false)), "C1");

        var r1 = await admin.PostAsJsonAsync("/api/residents", Ficha(deshabilitada));
        var r2 = await admin.PostAsJsonAsync("/api/residents", Ficha(deCerrada));
        var r3 = await admin.PostAsJsonAsync("/api/residents", Ficha(999999));

        Assert.Equal(HttpStatusCode.Conflict, r1.StatusCode);
        Assert.Contains("deshabilitada", await Mensaje(r1));
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
        Assert.Contains("inactiva", await Mensaje(r2));
        Assert.Equal(HttpStatusCode.NotFound, r3.StatusCode);
        Assert.Equal(0, Residentes());
    }

    /// <summary>Doble clic o dos usuarios a la vez sobre la misma cama: una sola alta, la otra recibe "Esa cama está ocupada".</summary>
    [Fact]
    public async Task HU06b_DaAlta_DosPedidosSimultaneosMismaCama_UnaSolaAlta()
    {
        var admin = await Admin();
        var c1 = Cama(Habitacion(Residencia()), "C1");

        var rs = await Task.WhenAll(Enumerable.Range(0, 6).Select(i =>
            admin.PostAsJsonAsync("/api/residents", Ficha(c1, apellido: $"Demo {i}"))));

        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.Created));
        Assert.All(rs.Where(x => x.StatusCode != HttpStatusCode.Created), x => Assert.Equal(HttpStatusCode.Conflict, x.StatusCode));
        Assert.Equal(1, Residentes());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={c1}"));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='residents'"));
    }

    /// <summary>D5 / RNF02: sin permiso "modificar" en Residentes el backend rechaza el alta y el listado.</summary>
    [Fact]
    public async Task HU06b_DaAlta_UsuarioSinPermisoModificar_BackendRechaza()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var c1 = Cama(Habitacion(unidad), "C1");
        var lector = await _f.CrearUsuario(admin, "verresid_test", "Verresid-test-1");
        await _f.Permisos(admin, lector, "residentes", true, false);
        var otro = await _f.CrearUsuario(admin, "otromod_test", "Otromod-test-1");
        await _f.Permisos(admin, otro, "habitaciones", true, true);
        var editor = await _f.CrearUsuario(admin, "modresid_test", "Modresid-test-1");
        await _f.Permisos(admin, editor, "residentes", true, true);

        var uVer = await _f.ClienteConSesion("verresid_test", "Verresid-test-1");
        var uOtro = await _f.ClienteConSesion("otromod_test", "Otromod-test-1");
        var uMod = await _f.ClienteConSesion("modresid_test", "Modresid-test-1");

        Assert.Equal(HttpStatusCode.Forbidden, (await uVer.PostAsJsonAsync("/api/residents", Ficha(c1))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uOtro.PostAsJsonAsync("/api/residents", Ficha(c1))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uOtro.GetAsync($"/api/residents/available-beds?unitId={unidad}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PostAsJsonAsync("/api/residents", Ficha(c1))).StatusCode);
        Assert.Equal(0, Residentes());

        // Con "modificar" en Residentes sí puede.
        Assert.Equal(HttpStatusCode.OK, (await uMod.GetAsync($"/api/residents/available-beds?unitId={unidad}")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await uMod.PostAsJsonAsync("/api/residents", Ficha(c1))).StatusCode);
    }

    /// <summary>Importe de cuota inválido: cero o negativo (decidido 18/12), con más de 2 decimales o fuera de numeric(12,2).</summary>
    [Fact]
    public async Task HU06b_Guarda_CuotaInvalida_SenalaCampo()
    {
        var admin = await Admin();
        var c1 = Cama(Habitacion(Residencia()), "C1");

        foreach (var cuota in new[] { 0m, -1m, 300.123m, 10_000_000_000m })
        {
            var r = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, cuota: cuota));
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Contains("monthlyFeeAmount", Campos(await r.Content.ReadFromJsonAsync<JsonElement>()));
        }
        Assert.Equal(0, Residentes());
    }

    /// <summary>
    /// Email con un carácter de control (NUL, BEL): se rechaza con 400 y el campo señalado,
    /// sin llegar a PostgreSQL (un NUL ahí daba 500). Revisión QA del PR #34.
    /// </summary>
    [Theory]
    [InlineData("a\0b@example.com")]
    [InlineData("residente\u0007@example.com")]
    public async Task HU06b_Guarda_EmailConCaracterDeControl_SenalaCampo(string email)
    {
        var admin = await Admin();
        var c1 = Cama(Habitacion(Residencia()), "C1");

        var r = await admin.PostAsJsonAsync("/api/residents", Ficha(c1, email: email));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("email", Campos(await r.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(0, Residentes());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM bed_assignments"));
    }
}
