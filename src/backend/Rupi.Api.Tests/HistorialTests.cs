using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// HU19 (consultar el historial de acciones, lectura de audit_log): un test por criterio, con los nombres del plan
/// (docs/testing). Datos inventados (spec, sección 6): 3 acciones de 2 usuarios en 2 residencias.
/// La base guarda la hora en UTC; los filtros de fecha son días de Córdoba (UTC-3).
/// </summary>
public class HistorialTests : IDisposable
{
    private readonly RupiFactory _f;

    public HistorialTests() { RupiFactory.ReiniciarBase(); _f = new RupiFactory(); }
    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Leer(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private record Datos(int AdminId, int OperadorId, int Residencia1, int Residencia2);

    /// <summary>Carga las 3 acciones de prueba directo en la base (como las escribirían los otros módulos).</summary>
    private async Task<Datos> CargarAcciones(HttpClient admin)
    {
        var operador = await _f.CrearUsuario(admin, "operador_test", "Operador-test-1");
        var adminId = RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");
        var r1 = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia historial 1','residencia',true) RETURNING id");
        var r2 = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia historial 2','residencia',true) RETURNING id");
        // 05/03 10:00 de Córdoba
        RupiFactory.Escalar<int>($@"INSERT INTO audit_log(user_id,action_at,action,table_name,record_id,business_unit_id,detail)
            VALUES ({adminId},'2027-03-05 13:00:00','anular','cash_movements',2,{r1},'{{""antes"":{{""is_voided"":false}},""despues"":{{""is_voided"":true}}}}') RETURNING id");
        // 06/03 23:30 de Córdoba (en UTC ya es 07/03): cuenta como día 06
        RupiFactory.Escalar<int>($@"INSERT INTO audit_log(user_id,action_at,action,table_name,record_id,business_unit_id,detail)
            VALUES ({operador},'2027-03-07 02:30:00','modificar','residents',1,{r2},'{{""antes"":{{""monthly_fee_amount"":300.00}},""despues"":{{""monthly_fee_amount"":350.00}}}}') RETURNING id");
        // 08/03 09:00 de Córdoba
        RupiFactory.Escalar<int>($@"INSERT INTO audit_log(user_id,action_at,action,table_name,record_id,business_unit_id,detail)
            VALUES ({operador},'2027-03-08 12:00:00','crear','rooms',5,{r1},'{{""despues"":{{""number"":""H3""}}}}') RETURNING id");
        return new Datos(adminId, operador, r1, r2);
    }

    // ---- CA1 [normal]
    [Fact]
    public async Task HU19_AbreHistorialFiltraFecha_Administrador_VeQuienHizoCuando()
    {
        var admin = await Admin();
        var d = await CargarAcciones(admin);

        // Por fecha (días de Córdoba, ambos inclusive): la del 05 y la del 06 a las 23:30; no la del 08.
        var r = await admin.GetAsync("/api/audit-log?from=2027-03-05&to=2027-03-06");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Leer(r);
        Assert.Equal(2, j.GetProperty("total").GetInt32());
        var items = j.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);

        // Más reciente primero: quién, qué, cuándo, valor anterior y nuevo.
        var mod = items[0];
        Assert.Equal(d.OperadorId, mod.GetProperty("userId").GetInt32());
        Assert.Equal("operador_test", mod.GetProperty("userName").GetString());
        Assert.Equal("modificar", mod.GetProperty("action").GetString());
        Assert.Equal("residents", mod.GetProperty("tableName").GetString());
        Assert.Equal(1, mod.GetProperty("recordId").GetInt32());
        Assert.Equal(d.Residencia2, mod.GetProperty("businessUnitId").GetInt32());
        Assert.Equal(new DateTimeOffset(2027, 3, 6, 23, 30, 0, TimeSpan.FromHours(-3)), mod.GetProperty("actionAt").GetDateTimeOffset());
        Assert.Equal(300.00m, mod.GetProperty("valorAnterior").GetProperty("monthly_fee_amount").GetDecimal());
        Assert.Equal(350.00m, mod.GetProperty("valorNuevo").GetProperty("monthly_fee_amount").GetDecimal());

        var anul = items[1];
        Assert.Equal(RupiFactory.AdminUser, anul.GetProperty("userName").GetString());
        Assert.Equal("anular", anul.GetProperty("action").GetString());
        Assert.False(anul.GetProperty("valorAnterior").GetProperty("is_voided").GetBoolean());
        Assert.True(anul.GetProperty("valorNuevo").GetProperty("is_voided").GetBoolean());

        // Por usuario: las 2 del operador.
        var porUsuario = await Leer(await admin.GetAsync($"/api/audit-log?userId={d.OperadorId}"));
        Assert.Equal(2, porUsuario.GetProperty("total").GetInt32());
        Assert.All(porUsuario.GetProperty("items").EnumerateArray(), x => Assert.Equal("operador_test", x.GetProperty("userName").GetString()));

        // Por residencia: las 2 de la residencia 1.
        var porResidencia = await Leer(await admin.GetAsync($"/api/audit-log?unitId={d.Residencia1}"));
        Assert.Equal(2, porResidencia.GetProperty("total").GetInt32());
        Assert.Equal(new[] { "crear", "anular" },
            porResidencia.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("action").GetString()).ToArray());
    }

    // ---- CA2 [error]
    [Fact]
    public async Task HU19_AbreHistorial_UsuarioSinPermisoVer_Rechaza()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "cajero_test", "Cajero-test-12");
        await _f.Permisos(admin, id, "caja", true, true); // tiene permisos, pero no sobre Auditoría
        var u = await _f.ClienteConSesion("cajero_test", "Cajero-test-12");

        var r = await u.GetAsync("/api/audit-log");

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Contains("No tenés acceso", (await Leer(r)).GetProperty("mensaje").GetString());

        // Con 'ver' en Auditoría (lo asigna el Administrador) sí abre: el permiso es por módulo.
        await _f.Permisos(admin, id, "auditoria", true, false);
        Assert.Equal(HttpStatusCode.OK, (await u.GetAsync("/api/audit-log")).StatusCode);
    }

    // ---- CA3 [borde]
    [Fact]
    public async Task HU19_Consulta_FiltroSinResultados_MuestraVacioMensaje()
    {
        var admin = await Admin();
        await CargarAcciones(admin);

        var r = await admin.GetAsync("/api/audit-log?from=2030-01-01&to=2030-01-31");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Leer(r);
        Assert.Equal(0, j.GetProperty("items").GetArrayLength());
        Assert.Equal(0, j.GetProperty("total").GetInt32());
        Assert.Equal("No hay acciones registradas con esos filtros", j.GetProperty("mensaje").GetString());
    }

    // ---- CA4 [error]
    [Fact]
    public async Task HU19_AlguienIntentaModificarloBorrarlo_RegistroHistorial_Rechaza()
    {
        var admin = await Admin();
        var d = await CargarAcciones(admin);
        var antes = await Leer(await admin.GetAsync($"/api/audit-log?unitId={d.Residencia2}"));
        Assert.Equal(1, antes.GetProperty("total").GetInt32());
        var id = antes.GetProperty("items")[0].GetProperty("id").GetInt32();
        var filas = RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log");

        // El API no ofrece ninguna forma de modificar ni borrar un registro (ni siquiera al Administrador).
        var cambio = JsonContent.Create(new { action = "crear", detail = "borrado" });
        foreach (var (metodo, ruta) in new[]
        {
            ("PUT", $"/api/audit-log/{id}"), ("PATCH", $"/api/audit-log/{id}"), ("DELETE", $"/api/audit-log/{id}"),
            ("PUT", "/api/audit-log"), ("PATCH", "/api/audit-log"), ("DELETE", "/api/audit-log"), ("POST", "/api/audit-log"),
        })
        {
            var r = await admin.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), ruta) { Content = cambio });
            Assert.True(r.StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotFound,
                $"{metodo} {ruta} devolvió {(int)r.StatusCode}");
        }

        // Sin efecto: el registro sigue igual y no se agregó ni quitó ninguno.
        var despues = await Leer(await admin.GetAsync($"/api/audit-log?unitId={d.Residencia2}"));
        Assert.Equal(antes.GetProperty("items")[0].GetRawText(), despues.GetProperty("items")[0].GetRawText());
        Assert.Equal(filas, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log"));

        // Y la base también lo rechaza aunque alguien entre por fuera del API (trigger trg_audit_log_inmutable, ADR-006).
        var upd = Assert.ThrowsAny<Npgsql.PostgresException>(() =>
            RupiFactory.Escalar<int>($"UPDATE audit_log SET detail='x' WHERE id={id} RETURNING id"));
        Assert.Contains("solo agregado", upd.MessageText);
        Assert.ThrowsAny<Npgsql.PostgresException>(() =>
            RupiFactory.Escalar<int>($"DELETE FROM audit_log WHERE id={id} RETURNING id"));
        Assert.Equal(filas, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log"));
    }

    // ---- Validación de los filtros de fecha (hallazgo de la revisión QA del PR #35): una fecha absurda daba 500.
    [Theory]
    [InlineData("to=9999-12-31", "to")]
    [InlineData("from=9999-12-31", "from")]
    [InlineData("from=2101-01-01&to=2101-01-02", "from")]
    public async Task HU19_Consulta_FechaPosteriorAlTope_Rechaza400ConCampo(string consulta, string campo)
    {
        var admin = await Admin();

        var r = await admin.GetAsync($"/api/audit-log?{consulta}");

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await Leer(r);
        Assert.Contains("31/12/2100", j.GetProperty("mensaje").GetString());
        var errores = j.GetProperty("errores");
        Assert.Contains(errores.EnumerateArray(), e =>
            e.GetProperty("campo").GetString() == campo && e.GetProperty("mensaje").GetString()!.Contains("31/12/2100"));
    }

    [Fact]
    public async Task HU19_Consulta_FechasEnLosTopes_Responde200()
    {
        var admin = await Admin();

        var r = await admin.GetAsync("/api/audit-log?from=0001-01-01&to=2100-12-31");

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }
}
