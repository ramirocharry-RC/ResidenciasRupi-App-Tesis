using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Pedidos que no se pueden leer (JSON roto, tipo equivocado, fecha inválida, parámetro de consulta mal formado):
/// el 400 tiene el mismo formato que el resto del backend (`mensaje` para el cartel y `errores[{campo, mensaje}]`),
/// en español y sin detalles internos. Hallazgo transversal de QA (informe del 13/12).
/// </summary>
public class FormatoDeErroresTests : IDisposable
{
    private readonly RupiFactory _f;

    public FormatoDeErroresTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private static StringContent Json(string crudo) => new(crudo, Encoding.UTF8, "application/json");

    /// <summary>Verifica el formato común y devuelve los errores por campo.</summary>
    private static async Task<List<(string campo, string mensaje)>> Leer400(HttpResponseMessage r)
    {
        var cuerpo = await r.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        // Sin el texto en inglés ni los detalles internos del ProblemDetails automático.
        foreach (var prohibido in new[] { "One or more", "validation errors", "could not be converted", "is not valid",
                     "is required", "LineNumber", "BytePosition", "System.", "traceId", "\"title\"", "\"errors\"", "$." })
            Assert.DoesNotContain(prohibido, cuerpo);

        var raiz = JsonDocument.Parse(cuerpo).RootElement;
        Assert.False(string.IsNullOrWhiteSpace(raiz.GetProperty("mensaje").GetString()));
        return raiz.GetProperty("errores").EnumerateArray()
            .Select(e => (e.GetProperty("campo").GetString()!, e.GetProperty("mensaje").GetString()!))
            .ToList();
    }

    [Fact]
    public async Task Api_JsonRoto_Devuelve400EnEspanolConMensajeYErrores()
    {
        var r = await _f.CreateClient().PostAsync("/api/auth/login", Json("{\"userName\": \"admin\", \"password\": "));

        var errores = await Leer400(r);

        Assert.Contains("El formato del pedido no es válido", await r.Content.ReadAsStringAsync());
        Assert.All(errores, e => Assert.DoesNotContain("$", e.campo));
    }

    [Fact]
    public async Task Api_CuerpoVacio_Devuelve400EnEspanolConMensajeYErrores()
    {
        var r = await _f.CreateClient().PostAsync("/api/auth/login", Json(""));

        await Leer400(r);

        Assert.Contains("El formato del pedido no es válido", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Api_NumeroEnCampoDeTexto_Devuelve400ConElCampoEnCamelCase()
    {
        var r = await _f.CreateClient().PostAsync("/api/auth/login", Json("{\"userName\": 123, \"password\": \"x\"}"));

        var errores = await Leer400(r);

        Assert.Contains(errores, e => e.campo == "userName" && e.mensaje == "El valor de userName no tiene el formato esperado");
    }

    [Fact]
    public async Task Api_TextoEnCampoBooleanoDeUnaLista_Devuelve400ConElCampoYSuPosicion()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "formato_test", "Formato-test-1");

        var r = await admin.PutAsync($"/api/usuarios/{id}/permisos",
            Json("[{\"moduleCode\": \"caja\", \"canView\": \"si\", \"canModify\": false}]"));

        var errores = await Leer400(r);

        Assert.Contains(errores, e => e.campo == "[0].canView");
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM user_module_permissions WHERE user_id={id}"));
    }

    [Fact]
    public async Task Api_FechaInvalida_Devuelve400ConElCampoFecha()
    {
        var r = await _f.CreateClient().PostAsync("/api/prueba/formato",
            Json("{\"fecha\": \"2026-13-45\", \"importe\": 10.5, \"nombre\": \"Ana\"}"));

        var errores = await Leer400(r);

        Assert.Contains(errores, e => e.campo == "fecha" && e.mensaje == "El valor de fecha no tiene el formato esperado");
    }

    [Fact]
    public async Task Api_CampoObligatorioAusente_Devuelve400EnEspanol()
    {
        var r = await _f.CreateClient().PostAsync("/api/prueba/formato", Json("{\"fecha\": \"2026-03-01\", \"importe\": 10.5}"));

        var errores = await Leer400(r);

        Assert.Contains(errores, e => e.campo == "nombre" && e.mensaje == "Falta el valor de nombre");
    }

    [Fact]
    public async Task Api_ParametroDeConsultaMalFormado_Devuelve400ConElCampo()
    {
        var r = await _f.CreateClient().GetAsync("/api/prueba/formato?pagina=abc");

        var errores = await Leer400(r);

        Assert.Contains(errores, e => e.campo == "pagina" && e.mensaje == "El valor de pagina no tiene el formato esperado");
        Assert.Contains("El formato del pedido no es válido", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Api_PedidoBienFormado_SigueFuncionando()
    {
        var c = _f.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/prueba/formato?pagina=2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/prueba/formato",
            new { fecha = "2026-03-01", importe = 10.5m, nombre = "Ana" })).StatusCode);
    }
}
