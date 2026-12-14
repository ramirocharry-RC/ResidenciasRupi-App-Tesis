using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// HU06a Reservas: HU06a1 Registrar reserva de cama, HU06a2 Reservar para el año siguiente y HU06a3 Consultar reservas de camas.
/// Un test por criterio, con los nombres del plan (docs/testing/Matriz-criterio-caso-de-prueba.csv), contra PostgreSQL real.
/// Residencias, habitaciones, camas, residentes y asignaciones se insertan directo en la base: su ABM es de otras historias
/// (HU12, HU14, HU06b). Los años son relativos al año en curso (hora de Córdoba) para que los tests no venzan. Datos inventados.
/// </summary>
public class ReservasTests : IDisposable
{
    private readonly RupiFactory _f;

    public ReservasTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    // Argentina: UTC-3 sin horario de verano.
    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));
    private static int Anio => Hoy.Year;

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private static int AdminId() => RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");

    private static int Residencia(string nombre = "Residencia demo 1", bool activa = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO business_units(name,unit_type,is_active) VALUES ('{nombre}','residencia',{activa}) RETURNING id");

    private static int Habitacion(int unidad, string numero = "H4") =>
        RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({unidad},'{numero}','cuádruple','femenino') RETURNING id");

    private static int Cama(int habitacion, string numero = "C1", bool activa = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({habitacion},'{numero}',{activa}) RETURNING id");

    private static int Residente(string apellido = "Demo", bool activo = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Residente','{apellido}',300.00,{activo}) RETURNING id");

    private static void Ocupar(int cama) =>
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({Residente("Ocupante")},{cama},'{Hoy.AddMonths(-1):yyyy-MM-dd}',NULL) RETURNING id");

    private static int ReservaEnBase(int residente, int cama, int anio) =>
        RupiFactory.Escalar<int>($"INSERT INTO bed_reservations(resident_id,bed_id,reservation_year,reservation_date) VALUES ({residente},{cama},{anio},'{Hoy:yyyy-MM-dd}') RETURNING id");

    private static int Reservas() => RupiFactory.Escalar<int>("SELECT count(*) FROM bed_reservations");

    private static Task<HttpResponseMessage> Reservar(HttpClient c, int residente, int cama, int anio) =>
        c.PostAsJsonAsync("/api/reservations", new { residentId = residente, bedId = cama, reservationYear = anio });

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<List<JsonElement>> Listar(HttpClient c, int unidad, int anio)
    {
        var r = await c.GetAsync($"/api/reservations?unitId={unidad}&year={anio}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await Json(r)).GetProperty("reservas").EnumerateArray().ToList();
    }

    // ---- HU06a1 Registrar reserva de cama
    [Fact]
    public async Task HU06a1_RegistraReserva_CamaLibre_QuedaListaReservas()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad, "H4"), "C1");
        var residente = Residente("Demo");

        var r = await Reservar(admin, residente, cama, Anio + 1);

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await Json(r)).GetProperty("id").GetInt32();
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM bed_reservations WHERE id={id} AND resident_id={residente} AND bed_id={cama} AND reservation_year={Anio + 1} AND reservation_date='{Hoy:yyyy-MM-dd}'"));

        var fila = Assert.Single(await Listar(admin, unidad, Anio + 1));
        Assert.Equal(id, fila.GetProperty("id").GetInt32());
        Assert.Equal("Residente Demo", fila.GetProperty("residente").GetString());
        Assert.Equal("Residencia demo 1", fila.GetProperty("residencia").GetString());
        Assert.Equal("H4", fila.GetProperty("habitacion").GetString());
        Assert.Equal("C1", fila.GetProperty("cama").GetString());
        Assert.Equal(Anio + 1, fila.GetProperty("anio").GetInt32());
        Assert.Equal(Hoy.ToString("yyyy-MM-dd"), fila.GetProperty("fecha").GetString());
    }

    [Fact]
    public async Task HU06a1_ReservaOtraVez_CamaYaReservadaEsas_Rechaza()
    {
        var admin = await Admin();
        var hab = Habitacion(Residencia());
        var cama = Cama(hab, "C1");
        Assert.Equal(HttpStatusCode.Created, (await Reservar(admin, Residente("Uno"), cama, Anio + 1)).StatusCode);

        var otraVez = await Reservar(admin, Residente("Dos"), cama, Anio + 1);

        Assert.Equal(HttpStatusCode.Conflict, otraVez.StatusCode);
        Assert.Contains("reservada", (await Json(otraVez)).GetProperty("mensaje").GetString());
        Assert.Equal(1, Reservas());

        // Una cama ocupada tampoco se reserva (SSD 10: "Esa cama está ocupada o reservada").
        var ocupada = Cama(hab, "C2");
        Ocupar(ocupada);
        var r = await Reservar(admin, Residente("Tres"), ocupada, Anio + 1);
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("Esa cama está ocupada", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(1, Reservas());

        // Control: la misma cama en otro año (otras fechas) sí se reserva.
        Assert.Equal(HttpStatusCode.Created, (await Reservar(admin, Residente("Cuatro"), cama, Anio)).StatusCode);
        Assert.Equal(2, Reservas());
    }

    /// <summary>La reserva no lleva plata (decisión de Ramiro 13/12): la seña es un ingreso de caja (HU04) con el concepto
    /// "Seña" y se vincula al residente en su cuenta corriente. Un campo `sena` en el pedido se ignora: ni se guarda ni se rechaza.</summary>
    [Fact]
    public async Task HU06a1_PedidoConSena_LaReservaNoLlevaPlata_SeIgnoraElCampo()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad));

        var r = await admin.PostAsJsonAsync("/api/reservations",
            new { residentId = Residente(), bedId = cama, reservationYear = Anio + 1, sena = 15000.50m });

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var fila = Assert.Single(await Listar(admin, unidad, Anio + 1));
        Assert.False(fila.TryGetProperty("sena", out _));
        Assert.Equal(1, Reservas());
    }

    [Fact]
    public async Task Robustez_ListadoReservas_PaginaConTotalYTopeDe100()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var hab = Habitacion(unidad);
        for (var i = 1; i <= 3; i++) ReservaEnBase(Residente(), Cama(hab, $"C{i}"), Anio + 1);
        var dos = await Json(await admin.GetAsync($"/api/reservations?unitId={unidad}&year={Anio + 1}&tamano=2"));
        Assert.Equal(2, dos.GetProperty("reservas").GetArrayLength());
        Assert.Equal(3, dos.GetProperty("total").GetInt32());
        Assert.Equal(100, (await Json(await admin.GetAsync("/api/reservations?tamano=100000"))).GetProperty("tamano").GetInt32());
        Assert.Equal(20, (await Json(await admin.GetAsync("/api/reservations"))).GetProperty("tamano").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/reservations?pagina=0")).StatusCode);
    }

    [Fact]
    public async Task HU06a1_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad, "H4"), "C1");

        var r = await Reservar(admin, Residente("Demo"), cama, Anio);

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await Json(r);
        var id = j.GetProperty("id").GetInt32();
        Assert.Equal($"Se reservó la cama H4-C1 para Residente Demo ({Anio})", j.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log WHERE table_name='bed_reservations' AND action='crear' AND record_id={id} AND user_id={AdminId()} AND business_unit_id={unidad} AND detail LIKE '%H4-C1%'"));
    }

    /// <summary>Complementario: validación en el backend, entidades inexistentes o inactivas y seña todavía sin lugar donde guardarse.</summary>
    [Fact]
    public async Task HU06a1_Reserva_DatosInvalidosOInactivos_Rechaza()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var hab = Habitacion(unidad);
        var cama = Cama(hab, "C1");
        var deshabilitada = Cama(hab, "C2", activa: false);
        var deCerrada = Cama(Habitacion(Residencia("Residencia demo cerrada", activa: false)));
        var residente = Residente();
        var inactivo = Residente("Baja", activo: false);

        var sinResidente = await admin.PostAsJsonAsync("/api/reservations", new { bedId = cama, reservationYear = Anio });
        Assert.Equal(HttpStatusCode.BadRequest, sinResidente.StatusCode);
        Assert.Contains((await Json(sinResidente)).GetProperty("errores").EnumerateArray(), e => e.GetProperty("campo").GetString() == "residentId");
        Assert.Equal(HttpStatusCode.BadRequest, (await Reservar(admin, residente, cama, Anio + 2)).StatusCode); // tope: año en curso o siguiente
        Assert.Equal(HttpStatusCode.NotFound, (await Reservar(admin, 9999, cama, Anio)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Reservar(admin, inactivo, cama, Anio)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Reservar(admin, residente, 9999, Anio)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Reservar(admin, residente, deshabilitada, Anio)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Reservar(admin, residente, deCerrada, Anio)).StatusCode);

        Assert.Equal(0, Reservas());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='bed_reservations'"));
    }

    /// <summary>Complementario: dos pedidos simultáneos sobre la misma cama y año (doble clic) dejan una sola reserva (bloqueo FOR UPDATE de la cama).</summary>
    [Fact]
    public async Task HU06a1_ReservaSimultanea_MismaCamaMismoAno_SoloUna()
    {
        var admin = await Admin();
        var cama = Cama(Habitacion(Residencia()));
        var residentes = Enumerable.Range(1, 6).Select(i => Residente($"Simultaneo{i}")).ToList();

        var rs = await Task.WhenAll(residentes.Select(id => Reservar(admin, id, cama, Anio + 1)));

        Assert.Equal(1, rs.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(rs.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(1, Reservas());
    }

    /// <summary>
    /// Complementario (revisión del PR #36): la reserva toma FOR SHARE sobre la residencia antes de bloquear la cama, en el
    /// mismo orden que HU06b (residencia → cama). Mientras otra transacción tiene la residencia bloqueada (como la
    /// inactivación de HU12 o la modificación de HU14), la reserva espera sin tener la cama tomada; si esa transacción
    /// inactiva la residencia, la reserva ve el cambio y no se registra. Determinista: espera a que el pedido quede
    /// bloqueado por la conexión de la prueba (pg_blocking_pids) antes de seguir.
    /// </summary>
    [Fact]
    public async Task HU06a1_ReservaMientrasSeInactivaLaResidencia_EsperaSinTomarLaCama_YNoReserva()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad));
        var residente = Residente();

        await using var cn = new Npgsql.NpgsqlConnection(RupiFactory.Conexion);
        await cn.OpenAsync();
        await using var tx = await cn.BeginTransactionAsync();
        await Ejecutar(cn, $"SELECT id FROM business_units WHERE id = {unidad} FOR UPDATE");
        var pid = await Ejecutar(cn, "SELECT pg_backend_pid()");

        var pedido = Reservar(admin, residente, cama, Anio + 1);
        var hasta = DateTime.UtcNow.AddSeconds(20);
        // Se consulta desde otra conexión: dentro de una transacción pg_stat_activity queda fijo en la primera lectura.
        while (RupiFactory.Escalar<long>($"SELECT count(*) FROM pg_stat_activity WHERE {pid} = ANY(pg_blocking_pids(pid))") == 0)
        {
            Assert.True(DateTime.UtcNow < hasta, "El pedido de reserva nunca quedó esperando el bloqueo de la residencia");
            Assert.False(pedido.IsCompleted, "La reserva terminó sin esperar el bloqueo de la residencia");
            await Task.Delay(50);
        }

        // Mientras espera, la cama no está tomada por la reserva (orden residencia → cama, sin deadlock con HU14).
        Assert.Equal(1, await Ejecutar(cn, $"SELECT count(*) FROM (SELECT id FROM beds WHERE id = {cama} FOR UPDATE SKIP LOCKED) s"));

        await Ejecutar(cn, $"UPDATE business_units SET is_active = false WHERE id = {unidad}");
        await tx.CommitAsync();

        var r = await pedido;
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Equal(0, Reservas());
    }

    private static async Task<long> Ejecutar(Npgsql.NpgsqlConnection cn, string sql)
    {
        await using var cmd = new Npgsql.NpgsqlCommand(sql, cn);
        var v = await cmd.ExecuteScalarAsync();
        return v is null or DBNull ? 0 : Convert.ToInt64(v);
    }

    // ---- HU06a2 Reservar para el año siguiente
    [Fact]
    public async Task HU06a2_RegistraReserva_AnoSiguiente_QuedaAsociadaEseAno()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad));

        var r = await Reservar(admin, Residente(), cama, Anio + 1);

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await Json(r)).GetProperty("id").GetInt32();
        Assert.Equal(Anio + 1, RupiFactory.Escalar<int>($"SELECT reservation_year FROM bed_reservations WHERE id={id}"));
        Assert.Equal(id, Assert.Single(await Listar(admin, unidad, Anio + 1)).GetProperty("id").GetInt32());
        Assert.Empty(await Listar(admin, unidad, Anio));
    }

    [Fact]
    public async Task HU06a2_IntentaReservar_FechaPasada_Rechaza()
    {
        var admin = await Admin();
        var cama = Cama(Habitacion(Residencia()));

        var r = await Reservar(admin, Residente(), cama, Anio - 1);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await Json(r);
        Assert.Contains("año pasado", j.GetProperty("mensaje").GetString());
        Assert.Contains(j.GetProperty("errores").EnumerateArray(), e => e.GetProperty("campo").GetString() == "reservationYear");
        Assert.Equal(0, Reservas());
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='bed_reservations'"));
    }

    [Fact]
    public async Task HU06a2_ConsultaOcupacionActual_ReservaOtroAno_NoCuenta()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var hab = Habitacion(unidad);
        Ocupar(Cama(hab, "C1"));
        var reservada = Cama(hab, "C2");
        Assert.Equal(HttpStatusCode.Created, (await Reservar(admin, Residente(), reservada, Anio + 1)).StatusCode);

        // Ocupación actual (HU14b): la reserva del año siguiente no ocupa la cama.
        var disp = await Json(await admin.GetAsync($"/api/beds/availability?unitId={unidad}"));
        var camas = disp.GetProperty("habitaciones")[0].GetProperty("camas").EnumerateArray().ToList();
        Assert.Equal("libre", camas.Single(c => c.GetProperty("id").GetInt32() == reservada).GetProperty("estado").GetString());

        var occ = await Json(await admin.GetAsync($"/api/beds/occupancy?from={Hoy:yyyy-MM-dd}&to={Hoy:yyyy-MM-dd}"));
        var fila = occ.GetProperty("residencias").EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == unidad);
        Assert.Equal((2, 1, 50.00m), (fila.GetProperty("camas").GetInt32(), fila.GetProperty("ocupadas").GetInt32(), fila.GetProperty("porcentaje").GetDecimal()));
    }

    [Fact]
    public async Task HU06a2_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad, "H2"), "C3");

        var r = await Reservar(admin, Residente("Siguiente"), cama, Anio + 1);

        var j = await Json(r);
        var id = j.GetProperty("id").GetInt32();
        Assert.Equal($"Se reservó la cama H2-C3 para Residente Siguiente ({Anio + 1})", j.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log WHERE table_name='bed_reservations' AND action='crear' AND record_id={id} AND user_id={AdminId()} AND business_unit_id={unidad} AND detail LIKE '%\"reservation_year\":{Anio + 1}%'"));
    }

    // ---- HU06a3 Consultar reservas de camas
    [Fact]
    public async Task HU06a3_Consulta_FiltroResidenciaAno_ListanReservas()
    {
        var admin = await Admin();
        var a = Residencia("Residencia demo A");
        var b = Residencia("Residencia demo B");
        var ha = Habitacion(a, "H1");
        var hb = Habitacion(b, "H1");
        var r1 = ReservaEnBase(Residente("Uno"), Cama(ha, "C1"), Anio + 1);
        var r2 = ReservaEnBase(Residente("Dos"), Cama(ha, "C2"), Anio + 1);
        ReservaEnBase(Residente("Tres"), Cama(ha, "C3"), Anio);       // otro año
        ReservaEnBase(Residente("Cuatro"), Cama(hb, "C1"), Anio + 1); // otra residencia

        var r = await admin.GetAsync($"/api/reservations?unitId={a}&year={Anio + 1}");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.False(j.GetProperty("vacio").GetBoolean());
        var filas = j.GetProperty("reservas").EnumerateArray().ToList();
        Assert.Equal(new[] { r1, r2 }, filas.Select(x => x.GetProperty("id").GetInt32()).Order().ToArray());
        Assert.All(filas, x => Assert.Equal("Residencia demo A", x.GetProperty("residencia").GetString()));
        Assert.All(filas, x => Assert.Equal(Anio + 1, x.GetProperty("anio").GetInt32()));
    }

    [Fact]
    public async Task HU06a3_Consulta_FiltroSinReservas_MuestraVacioMensaje()
    {
        var admin = await Admin();
        var unidad = Residencia();
        ReservaEnBase(Residente(), Cama(Habitacion(unidad)), Anio); // hay reservas, pero no del año filtrado

        var r = await admin.GetAsync($"/api/reservations?unitId={unidad}&year={Anio + 1}");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.True(j.GetProperty("vacio").GetBoolean());
        Assert.Contains("No hay reservas", j.GetProperty("mensaje").GetString());
        Assert.Empty(j.GetProperty("reservas").EnumerateArray());
    }

    [Fact]
    public async Task HU06a3_Consulta_UsuarioSinPermisoVer_Rechaza()
    {
        var admin = await Admin();
        var unidad = Residencia();
        var cama = Cama(Habitacion(unidad));
        var residente = Residente();
        var sin = await _f.CrearUsuario(admin, "sinreservas_test", "Sinreservas-test-1");
        await _f.Permisos(admin, sin, "caja", true, true); // tiene otro módulo, no reservas
        var lector = await _f.CrearUsuario(admin, "verreservas_test", "Verreservas-test-1");
        await _f.Permisos(admin, lector, "reservas", true, false);
        var uSin = await _f.ClienteConSesion("sinreservas_test", "Sinreservas-test-1");
        var uVer = await _f.ClienteConSesion("verreservas_test", "Verreservas-test-1");
        var url = $"/api/reservations?unitId={unidad}&year={Anio + 1}";

        Assert.Equal(HttpStatusCode.Forbidden, (await uSin.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(url)).StatusCode);

        // Con "ver" consulta, pero no reserva (el backend lo rechaza aunque no pase por la interfaz).
        Assert.Equal(HttpStatusCode.OK, (await uVer.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Reservar(uVer, residente, cama, Anio + 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Reservar(uSin, residente, cama, Anio + 1)).StatusCode);
        Assert.Equal(0, Reservas());
    }
}
