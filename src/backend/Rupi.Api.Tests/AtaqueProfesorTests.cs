using System.Net;
using System.Net.Http.Json;
using System.Text;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Lista de ataque de HU01, "cómo lo rompería un profesor" (Villagra, Bono, Gramajo): llamadas directas al API sin pasar
/// por la interfaz (F12), ids cambiados, doble clic y concurrencia, datos extremos. QA (Murat), 13/12. Datos inventados.
/// Regla: ninguna entrada hostil puede producir un 500 ni dejar datos a medias.
/// </summary>
public class AtaqueProfesorTests : IDisposable
{
    private readonly RupiFactory _f;
    public AtaqueProfesorTests() { RupiFactory.ReiniciarBase(); _f = new RupiFactory(); }
    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static void Sin500(HttpResponseMessage r, string que) =>
        Assert.True((int)r.StatusCode < 500, $"{que}: devolvió {(int)r.StatusCode}");

    // A1 doble clic / concurrencia en el alta
    [Fact]
    public async Task Ataque_DobleClic_AltaDelMismoUsuarioEnParalelo_UnoSoloQuedaYNingun500()
    {
        var admin = await Admin();
        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            admin.PostAsJsonAsync("/api/usuarios", new { userName = "doble_test", password = "Clave-larga-1234" })));

        Assert.Equal(1, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(respuestas.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM users WHERE user_name='doble_test'"));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='users' AND detail LIKE '%doble_test%'"));
    }

    // A2 doble clic en guardar permisos
    [Fact]
    public async Task Ataque_DobleClic_GuardarPermisosEnParalelo_UnaFilaPorModuloYNingun500()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "perm2_test", "Clave-larga-1234");
        var cuerpo = new[] { new { moduleCode = "caja", canView = true, canModify = true } };
        var rs = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => admin.PutAsJsonAsync($"/api/usuarios/{id}/permisos", cuerpo)));

        Assert.All(rs, r => Sin500(r, "PUT permisos concurrente"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM user_module_permissions WHERE user_id={id} AND module_code='caja'"));
    }

    // A3 ids cambiados desde F12
    [Theory]
    [InlineData("99999")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("2147483647")]
    public async Task Ataque_IdCambiado_PermisosDeUsuarioInexistente_Devuelve404(string id)
    {
        var admin = await Admin();
        var r = await admin.PutAsJsonAsync($"/api/usuarios/{id}/permisos", new[] { new { moduleCode = "caja", canView = true, canModify = false } });
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("99999999999999999999")]
    [InlineData("1%27%20OR%201=1")]
    public async Task Ataque_IdNoNumerico_NoDevuelve500(string id)
    {
        var admin = await Admin();
        var r = await admin.PutAsJsonAsync($"/api/usuarios/{id}/permisos", new[] { new { moduleCode = "caja", canView = true, canModify = false } });
        Sin500(r, $"id {id}");
    }

    // A4 cuerpos raros
    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[null]")]
    [InlineData("[{\"moduleCode\":\"caja\",\"canView\":\"si\"}]")]
    public async Task Ataque_PermisosConCuerpoRaro_NoDevuelve500(string cuerpo)
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "raro_test", "Clave-larga-1234");
        var r = await admin.PutAsync($"/api/usuarios/{id}/permisos", new StringContent(cuerpo, Encoding.UTF8, "application/json"));
        Sin500(r, $"cuerpo {cuerpo}");
    }

    [Fact]
    public async Task Ataque_PermisosConElMismoModuloRepetido_NoDevuelve500NiDuplica()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "repe_test", "Clave-larga-1234");
        var r = await admin.PutAsJsonAsync($"/api/usuarios/{id}/permisos", new[]
        {
            new { moduleCode = "caja", canView = true, canModify = false },
            new { moduleCode = "caja", canView = true, canModify = true },
        });
        Sin500(r, "módulo repetido");
        Assert.True(RupiFactory.Escalar<int>($"SELECT count(*) FROM user_module_permissions WHERE user_id={id} AND module_code='caja'") <= 1);
    }

    [Fact]
    public async Task Ataque_ContentTypeIncorrecto_NoDevuelve500()
    {
        var admin = await Admin();
        var r = await admin.PostAsync("/api/usuarios", new StringContent("userName=x&password=y", Encoding.UTF8, "application/x-www-form-urlencoded"));
        Sin500(r, "form-urlencoded");
    }

    // A5 nombres y claves extremos
    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    [InlineData("\t\n")]
    public async Task Ataque_NombreVacioOSoloEspacios_SeRechaza(string nombre)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = nombre, password = "Clave-larga-1234" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM users"));
    }

    [Fact]
    public async Task Ataque_NombreConEspaciosAlrededor_NoPermiteDuplicarUnoExistente()
    {
        var admin = await Admin();
        await _f.CrearUsuario(admin, "espacio_test", "Clave-larga-1234");
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = " espacio_test ", password = "Clave-larga-1234" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
    }

    [Fact]
    public async Task Ataque_NombreConOtraCapitalizacion_NoSePareceAUnoExistenteSinDecidirlo()
    {
        // Pregunta abierta para Ramiro: ¿"Admin_Test" y "admin_test" son el mismo usuario? Hoy se aceptan ambos.
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = RupiFactory.AdminUser.ToUpperInvariant(), password = "Clave-larga-1234" });
        Sin500(r, "mayúsculas");
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode); // si falla: se pueden crear usuarios que se confunden con el admin
    }

    [Theory]
    [InlineData("🙂🙂🙂")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("ñandú_áéíóú")]
    [InlineData("a\0b")]
    public async Task Ataque_NombreConUnicodeHtmlONulo_NoDevuelve500(string nombre)
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = nombre, password = "Clave-larga-1234" });
        Sin500(r, $"nombre {nombre}");
    }

    [Fact]
    public async Task Ataque_ContrasenaDeUnMegabyte_NoDevuelve500NiTardaDemasiado()
    {
        var admin = await Admin();
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "grande_test", password = new string('p', 1_000_000) });
        Sin500(r, "contraseña de 1 MB");
        Assert.True(reloj.Elapsed < TimeSpan.FromSeconds(5), $"tardó {reloj.Elapsed.TotalSeconds:0.0} s");
    }

    [Fact]
    public async Task Ataque_ContrasenaConTextoLiteralNull_SeTrataComoTexto()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "nulo_test", password = "null-null-null" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var c = await _f.ClienteConSesion("nulo_test", "null-null-null");
        Assert.NotNull(c);
    }

    // A6 sesión: cabeceras raras y token por otras vías
    [Theory]
    [InlineData("Bearer")]
    [InlineData("Bearer ")]
    [InlineData("Bearer a.b.c")]
    [InlineData("Basic YWRtaW46YWRtaW4=")]
    public async Task Ataque_AuthorizationMalformado_Devuelve401(string valor)
    {
        var c = _f.CreateClient();
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/prueba/caja");
        req.Headers.TryAddWithoutValidation("Authorization", valor);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task Ataque_TokenEnLaUrl_NoSeAcepta()
    {
        var c = _f.CreateClient();
        var login = await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });
        var token = RupiFactory.TokenDe(login);
        // Cliente nuevo: el que hizo login ya guarda la cookie de sesión, como un navegador.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync($"/api/prueba/caja?access_token={token}")).StatusCode);
    }

    // A7 métodos y rutas
    [Theory]
    [InlineData("PATCH", "/api/usuarios")] // GET /api/usuarios ahora es la lista paginada (ver PaginacionTests)
    [InlineData("DELETE", "/api/usuarios/1")]
    [InlineData("PUT", "/api/usuarios")]
    [InlineData("GET", "/api/auth/login")]
    [InlineData("POST", "/api/auth/login/x")]
    public async Task Ataque_MetodoORutaNoPrevista_NoDevuelve500NiExito(string metodo, string ruta)
    {
        var admin = await Admin();
        var r = await admin.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), ruta));
        Assert.True((int)r.StatusCode is >= 400 and < 500, $"{metodo} {ruta} devolvió {(int)r.StatusCode}");
    }

    [Fact]
    public async Task Ataque_NoSePuedeBorrarNiInactivarElAdministradorPorElApi()
    {
        var admin = await Admin();
        foreach (var m in new[] { "DELETE", "PATCH" })
            Assert.NotEqual(HttpStatusCode.OK, (await admin.SendAsync(new HttpRequestMessage(new HttpMethod(m), "/api/usuarios/1"))).StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM users WHERE user_name='{RupiFactory.AdminUser}' AND is_active"));
    }
}
