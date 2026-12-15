using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU06c CA2/CA5 (observaciones del residente): POST y GET /api/residents/{id}/notes. Datos inventados.</summary>
public class ObservacionesResidenteTests : IDisposable
{
    private readonly RupiFactory _f;

    public ObservacionesResidenteTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static int Residente(string nombre = "Ana", string apellido = "Demo") =>
        RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('{nombre}','{apellido}',1000,true) RETURNING id");
    private static Task<HttpResponseMessage> Nota(HttpClient c, int id, object cuerpo) => c.PostAsJsonAsync($"/api/residents/{id}/notes", cuerpo);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    // CA2 [normal]: una observación con fecha se guarda y se consulta.
    [Fact]
    public async Task HU06c_Registra_ObservacionConFecha_SeGuardaYSeLista()
    {
        var admin = await Admin();
        var id = Residente();
        var r = await Nota(admin, id, new { noteDate = "2026-12-10", text = "  Pidió cambio de habitación  ", isDebtDetail = false });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Contains("Se registró la observación de Ana Demo", (await Json(r)).GetProperty("mensaje").GetString());

        await Nota(admin, id, new { noteDate = "2026-12-12", text = "Más reciente", isDebtDetail = false });
        var lista = await Json(await admin.GetAsync($"/api/residents/{id}/notes"));
        Assert.Equal(2, lista.GetProperty("total").GetInt32());
        var items = lista.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("Más reciente", items[0].GetProperty("text").GetString());        // la más reciente primero
        Assert.Equal("Pidió cambio de habitación", items[1].GetProperty("text").GetString()); // sin espacios de los bordes
        Assert.Equal("2026-12-10", items[1].GetProperty("noteDate").GetString());
        Assert.False(items[1].GetProperty("isDebtDetail").GetBoolean());
        Assert.Equal(JsonValueKind.Null, items[1].GetProperty("amount").ValueKind);
    }

    // CA2 [normal]: un detalle de deuda lleva su importe (decimal) y queda marcado para el cuadro de deuda.
    [Fact]
    public async Task HU06c_Registra_DetalleDeDeudaConImporte_QuedaMarcadoYConImporte()
    {
        var admin = await Admin();
        var id = Residente();
        var r = await Nota(admin, id, new { noteDate = "2026-12-10", text = "Debe la luz de noviembre", isDebtDetail = true, amount = 150.00m });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var item = (await Json(await admin.GetAsync($"/api/residents/{id}/notes"))).GetProperty("items")[0];
        Assert.True(item.GetProperty("isDebtDetail").GetBoolean());
        Assert.Equal(150.00m, item.GetProperty("amount").GetDecimal());
    }

    // Borde/error: cada campo inválido se rechaza con 400 señalando el campo.
    [Theory]
    [InlineData("2026-12-10", "", false, null, "text")]
    [InlineData("2026-12-10", "   ", false, null, "text")]
    [InlineData(null, "algo", false, null, "noteDate")]
    [InlineData("1999-12-31", "algo", false, null, "noteDate")]
    [InlineData("2101-01-01", "algo", false, null, "noteDate")]
    [InlineData("2026-12-10", "algo", true, null, "amount")]
    [InlineData("2026-12-10", "algo", true, "0", "amount")]
    [InlineData("2026-12-10", "algo", true, "-5", "amount")]
    [InlineData("2026-12-10", "algo", true, "150.123", "amount")]
    [InlineData("2026-12-10", "algo", true, "10000000000", "amount")]
    [InlineData("2026-12-10", "algo", false, "50", "amount")]
    public async Task HU06c_Registra_CampoInvalido_Rechaza400SenialandoElCampo(string? fecha, string texto, bool deuda, string? importe, string campo)
    {
        var admin = await Admin();
        var id = Residente();
        var r = await Nota(admin, id, new { noteDate = fecha, text = texto, isDebtDetail = deuda, amount = importe is null ? (decimal?)null : decimal.Parse(importe, System.Globalization.CultureInfo.InvariantCulture) });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var errores = (await Json(r)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();
        Assert.Contains(campo, errores);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_notes"));
    }

    [Fact]
    public async Task HU06c_Registra_TextoMasLargoQueElLimite_Rechaza400()
    {
        var admin = await Admin();
        var id = Residente();
        Assert.Equal(HttpStatusCode.Created, (await Nota(admin, id, new { noteDate = "2026-12-10", text = new string('a', 500), isDebtDetail = false })).StatusCode);
        var r = await Nota(admin, id, new { noteDate = "2026-12-10", text = new string('a', 501), isDebtDetail = false });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("500", (await Json(r)).GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task HU06c_Registra_ResidenteInexistente_Devuelve404()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.NotFound, (await Nota(admin, 999999, new { noteDate = "2026-12-10", text = "algo", isDebtDetail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/residents/999999/notes")).StatusCode);
    }

    // CA4 [error]: registrar exige permiso de modificar; consultar, de ver; sin sesión, 401.
    [Fact]
    public async Task HU06c_RegistraOConsulta_UsuarioSinPermiso_Rechaza()
    {
        var admin = await Admin();
        var id = Residente();
        var ver = await _f.CrearUsuario(admin, "solo_ver_obs", "ClaveDePrueba-2026");
        await _f.Permisos(admin, ver, "residentes", true, false);
        var cv = await _f.ClienteConSesion("solo_ver_obs", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await cv.GetAsync($"/api/residents/{id}/notes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Nota(cv, id, new { noteDate = "2026-12-10", text = "algo", isDebtDetail = false })).StatusCode);

        var otro = await _f.CrearUsuario(admin, "sin_res_obs", "ClaveDePrueba-2026");
        await _f.Permisos(admin, otro, "caja", true, false);
        var co = await _f.ClienteConSesion("sin_res_obs", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.Forbidden, (await co.GetAsync($"/api/residents/{id}/notes")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync($"/api/residents/{id}/notes")).StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM resident_notes"));
    }

    // CA5 [normal, agregado]: el cartel con la acción realizada y una fila en audit_log (usuario, fecha y detalle antes/después).
    [Fact]
    public async Task HU06c_Registra_Observacion_EscribeAuditLogConUsuarioFechaYDetalle()
    {
        var admin = await Admin();
        var id = Residente();
        var r = await Nota(admin, id, new { noteDate = "2026-12-10", text = "Detalle", isDebtDetail = true, amount = 80.5m });
        var notaId = (await Json(r)).GetProperty("id").GetInt32();
        Assert.Equal(1, RupiFactory.Escalar<int>(
            $"SELECT count(*) FROM audit_log WHERE table_name='resident_notes' AND record_id={notaId} AND action='crear' AND user_id IS NOT NULL AND action_at IS NOT NULL AND detail IS NOT NULL"));
        var detalle = RupiFactory.Escalar<string>($"SELECT detail FROM audit_log WHERE table_name='resident_notes' AND record_id={notaId}");
        using var doc = JsonDocument.Parse(detalle);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.GetProperty("despues").ValueKind);
        Assert.Equal(id, doc.RootElement.GetProperty("despues").GetProperty("residentId").GetInt32());
    }
}
