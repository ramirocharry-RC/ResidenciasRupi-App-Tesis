using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07a (generar cuota mensual) y HU08 (concepto automático): un test por criterio. Datos inventados.</summary>
public class CuotasTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad;
    private int _hab;
    private int _camas;

    public CuotasTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo cuotas','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({_unidad},'H1','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private int Residente(string nombre, decimal cuota, bool activo = true, bool conCama = true)
    {
        var r = RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('{nombre}','Demo',{cuota.ToString(System.Globalization.CultureInfo.InvariantCulture)},{(activo ? "true" : "false")}) RETURNING id");
        if (conCama)
        {
            var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',true) RETURNING id");
            RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({r},{cama},'2027-01-01') RETURNING id");
        }
        return r;
    }

    private static object Periodo(string fecha) => new { period = fecha };

    // HU07a CA1
    [Fact]
    public async Task HU07a_GeneraCuotaMes_ResidenteCama_CreaValorSuFicha()
    {
        var admin = await Admin();
        var a = Residente("Ana", 300.50m);
        var b = Residente("Beto", 400m);
        var r = await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, j.GetProperty("creadas").GetInt32());
        Assert.Equal(300.50m, RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE resident_id={a} AND period='2027-03-01'"));
        Assert.Equal(400m, RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE resident_id={b} AND period='2027-03-01'"));
        // Vence el día 10 (Ramiro 13/12), pendiente y de tipo cuota.
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees WHERE due_date='2027-03-10' AND status='pendiente' AND concept_type='cuota'"));
    }

    // Decidido 18/12: la cuota mensual no puede valer 0. La base lo impide; si de todos modos hubiera un residente con 0 (por ejemplo, de una base vieja),
    // generar el mes no le crea una cuota de 0 y lo avisa.
    [Fact]
    public async Task HU07a_Genera_ResidenteConCuotaCero_NoCreaCuotaDeCero()
    {
        var admin = await Admin();
        using (var cn = new Npgsql.NpgsqlConnection(RupiFactory.Conexion))
        {
            cn.Open();
            new Npgsql.NpgsqlCommand("ALTER TABLE residents DROP CONSTRAINT IF EXISTS ck_resident_fee_pos; ALTER TABLE residents DROP CONSTRAINT IF EXISTS ck_resident_fee_nonneg", cn).ExecuteNonQuery();
        }
        var a = Residente("Ana", 300m);
        var cero = Residente("Cero", 0m);
        var r = await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, j.GetProperty("creadas").GetInt32());
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={cero}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={a}"));
        Assert.Contains("cuota 0", j.GetProperty("mensaje").GetString());
    }

    // HU07a CA2
    [Fact]
    public async Task HU07a_Genera_ResidenteSinCama_NoCreaCuota()
    {
        var admin = await Admin();
        var conCama = Residente("Con", 100m);
        var sinCama = Residente("Sin", 200m, conCama: false);
        Residente("Inactivo", 300m, activo: false);
        var j = await (await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-15"))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, j.GetProperty("creadas").GetInt32());
        Assert.Equal(1, j.GetProperty("sinCama").GetInt32());
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={sinCama}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={conCama} AND period='2027-03-01'"));
    }

    // HU07a CA3
    [Fact]
    public async Task HU07a_Repite_CuotaYaGeneradaMes_NoDuplica()
    {
        var admin = await Admin();
        Residente("Ana", 100m);
        Assert.Equal(1, (await (await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"))).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creadas").GetInt32());
        var j = await (await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-20"))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, j.GetProperty("creadas").GetInt32());
        Assert.Equal(1, j.GetProperty("yaExistian").GetInt32());
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees"));
        // Una cuota nueva de otro residente sí se agrega al repetir.
        Residente("Beto", 200m);
        Assert.Equal(1, (await (await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"))).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("creadas").GetInt32());
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees"));
    }

    [Fact]
    public async Task HU07a_DosGeneracionesAlMismoTiempo_NoDuplican()
    {
        var admin = await Admin();
        for (var i = 0; i < 5; i++) Residente($"R{i}", 100m);
        var rs = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"))));
        Assert.All(rs, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(5, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees"));
    }

    // HU07a CA4
    [Fact]
    public async Task HU07a_Completa_Accion_MuestraCartelYGuardaRegistroEnHistorial()
    {
        var admin = await Admin();
        var a = Residente("Ana", 100m);
        Residente("Beto", 100m);
        var j = await (await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("2", j.GetProperty("mensaje").GetString()!);
        Assert.Contains("03/2027", j.GetProperty("mensaje").GetString()!);
        Assert.Equal(2, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='monthly_fees' AND action='crear'"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='monthly_fees' AND detail LIKE '%03/2027%' AND record_id=(SELECT id FROM monthly_fees WHERE resident_id={a})"));
    }

    // HU08 CA1 y CA3
    [Theory]
    [InlineData("2027-09-01", "Alquiler mensual / Septiembre")]
    [InlineData("2027-03-01", "Alquiler mensual / Marzo")]
    [InlineData("2027-12-31", "Alquiler mensual / Diciembre")]
    public async Task HU08_Crea_CuotaGenerada_ConceptoCompletaSoloConElPeriodo(string periodo, string concepto)
    {
        var admin = await Admin();
        var r = Residente("Ana", 100m);
        await admin.PostAsJsonAsync("/api/fees/generate", Periodo(periodo));
        Assert.Equal(concepto, RupiFactory.Escalar<string>($"SELECT concept FROM monthly_fees WHERE resident_id={r}"));
    }

    // HU08 CA2 (interpretación): el concepto y el vencimiento de una cuota pendiente se pueden editar; una pagada no.
    [Fact]
    public async Task HU08_Cuota_ConceptoYVencimientoSePuedenEditarMientrasEstaPendiente()
    {
        var admin = await Admin();
        var r = Residente("Ana", 100m);
        await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        var id = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={r}");
        var ok = await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-03-20", concept = "Alquiler mensual / Marzo (ajustado)" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("2027-03-20", RupiFactory.Escalar<string>($"SELECT due_date::text FROM monthly_fees WHERE id={id}"));
        Assert.Equal("Alquiler mensual / Marzo (ajustado)", RupiFactory.Escalar<string>($"SELECT concept FROM monthly_fees WHERE id={id}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='monthly_fees' AND record_id={id} AND action='modificar'"));

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-03-20", concept = "  " })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/fees/999999", new { dueDate = "2027-03-20", concept = "x" })).StatusCode);
        RupiFactory.Escalar<int>($"UPDATE monthly_fees SET status='pagada' WHERE id={id} RETURNING id");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-03-25", concept = "otro" })).StatusCode);
    }

    // Hallazgo C1 del Probador: el vencimiento tiene el mismo límite de fechas (2000–2100) que el resto de la API.
    [Theory]
    [InlineData("9999-01-01")]
    [InlineData("2101-01-01")]
    [InlineData("1999-12-31")]
    public async Task HU08_EditarCuota_VencimientoFueraDe2000a2100_Devuelve400_YNoCambiaNada(string vence)
    {
        var admin = await Admin();
        var r = Residente("Ana", 100m);
        await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        var id = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={r}");
        var res = await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = vence, concept = "Alquiler mensual / Marzo" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var j = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("entre el 01/01/2000 y el 31/12/2100", j.GetProperty("mensaje").GetString()!);
        Assert.Equal("dueDate", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal("2027-03-10", RupiFactory.Escalar<string>($"SELECT due_date::text FROM monthly_fees WHERE id={id}"));
        // El último día permitido sí se acepta.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2100-12-31", concept = "Alquiler mensual / Marzo" })).StatusCode);
    }

    [Fact]
    public async Task HU08_EditarCuota_VencimientoAnteriorAlPeriodo_Devuelve400EnEspanol()
    {
        var admin = await Admin();
        var r = Residente("Ana", 100m);
        await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        var id = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={r}");
        var res = await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-02-28", concept = "Alquiler mensual / Marzo" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var j = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("vencimiento", j.GetProperty("mensaje").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("dueDate", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal("2027-03-10", RupiFactory.Escalar<string>($"SELECT due_date::text FROM monthly_fees WHERE id={id}"));
        // El primer día del período sí es válido.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-03-01", concept = "Alquiler mensual / Marzo" })).StatusCode);
    }

    [Fact]
    public async Task HU08_EditarCuota_ConceptoConCaracteresDeControl_Devuelve400()
    {
        var admin = await Admin();
        var r = Residente("Ana", 100m);
        await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        var id = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={r}");
        var res = await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-03-10", concept = "Alquiler\u0000 mensual\n" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("concept", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal("Alquiler mensual / Marzo", RupiFactory.Escalar<string>($"SELECT concept FROM monthly_fees WHERE id={id}"));
    }

    [Fact]
    public async Task HU08_EditarCuota_SinCambios_NoEscribeRegistroEnHistorial()
    {
        var admin = await Admin();
        var r = Residente("Ana", 100m);
        await admin.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"));
        var id = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={r}");
        var res = await admin.PutAsJsonAsync($"/api/fees/{id}", new { dueDate = "2027-03-10", concept = "  Alquiler mensual / Marzo  " });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='monthly_fees' AND record_id={id} AND action='modificar'"));
    }

    [Fact]
    public async Task HU07a_ConSoloPermisoVer_Devuelve403_YSinSesionDevuelve401()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "solo_ver_cuotas", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "cuotas", true, false);
        var ver = await _f.ClienteConSesion("solo_ver_cuotas", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PostAsJsonAsync("/api/fees/generate", Periodo("2027-03-01"))).StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees"));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"period\":\"no es fecha\"}")]
    [InlineData("{\"period\":\"1999-01-01\"}")]
    [InlineData("{\"period\":\"2101-01-01\"}")]
    public async Task HU07a_PeriodoFaltanteOInvalido_Devuelve400EnJsonPlano(string cuerpo)
    {
        var admin = await Admin();
        Residente("Ana", 100m);
        var r = await admin.PostAsync("/api/fees/generate", new StringContent(cuerpo, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.False(string.IsNullOrEmpty((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM monthly_fees"));
    }
}
