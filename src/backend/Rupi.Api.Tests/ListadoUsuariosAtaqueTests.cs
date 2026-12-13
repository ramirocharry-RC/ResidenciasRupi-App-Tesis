using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Lista de ataque de GET /api/usuarios (paginación, PR 29), QA (Murat), 13/12:
/// parámetros hostiles, abuso de tamaño, contaminación de parámetros, permisos y secretos en la respuesta.
/// </summary>
public class ListadoUsuariosAtaqueTests : IDisposable
{
    private readonly RupiFactory _f;
    public ListadoUsuariosAtaqueTests() { RupiFactory.ReiniciarBase(); _f = new RupiFactory(); }
    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    [Fact]
    public async Task Ataque_Listado_SinTokenOUsuarioComun_Devuelve401O403()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/usuarios")).StatusCode);

        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "comun_test", "Clave-larga-1234");
        await _f.Permisos(admin, id, "usuarios", true, true); // aunque tenga permiso del módulo, la lista es solo del Administrador
        var comun = await _f.ClienteConSesion("comun_test", "Clave-larga-1234");
        Assert.Equal(HttpStatusCode.Forbidden, (await comun.GetAsync("/api/usuarios")).StatusCode);
    }

    [Theory]
    [InlineData("pagina=0")]
    [InlineData("pagina=-1")]
    [InlineData("pagina=abc")]
    [InlineData("pagina=1.5")]
    [InlineData("pagina=1000001")]
    [InlineData("pagina=99999999999999999999")]
    [InlineData("pagina=1%27%20OR%201=1--")]
    [InlineData("tamano=abc")]
    [InlineData("tamano=99999999999999999999")]
    [InlineData("tamano=1%3BDROP%20TABLE%20users")]
    public async Task Ataque_Listado_ParametroInvalido_Devuelve400ConMensaje(string consulta)
    {
        var r = await (await Admin()).GetAsync("/api/usuarios?" + consulta);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("mensaje", await r.Content.ReadAsStringAsync());
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM information_schema.tables WHERE table_name='users'"));
    }

    [Theory]
    [InlineData("pagina=")]
    [InlineData("tamano=")]
    public async Task Ataque_Listado_ParametroVacio_SeTrataComoAusente(string consulta)
    {
        // Decisión de diseño de ASP.NET: un valor vacío equivale a "no enviado" y usa el valor por defecto.
        var r = await (await Admin()).GetAsync("/api/usuarios?" + consulta);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Theory]
    [InlineData("tamano=0", 1)]
    [InlineData("tamano=-5", 1)]
    [InlineData("tamano=100000", 100)]
    [InlineData("tamano=2147483647", 100)]
    public async Task Ataque_Listado_TamanoExtremo_SeAcotaYNoDevuelveTodo(string consulta, int maximoEsperado)
    {
        var admin = await Admin();
        for (var i = 0; i < 3; i++) await _f.CrearUsuario(admin, $"pag{i}_test", "Clave-larga-1234");
        var r = await admin.GetAsync("/api/usuarios?" + consulta);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(j.GetProperty("items").GetArrayLength() <= maximoEsperado);
    }

    [Theory]
    [InlineData("pagina=1&pagina=2")]
    [InlineData("pagina=1&pagina=abc")]
    [InlineData("tamano=5&tamano=100000")]
    [InlineData("page=2&size=1")]
    [InlineData("pagina[]=1")]
    public async Task Ataque_Listado_ParametrosRepetidosOAjenos_NoDevuelve500(string consulta)
    {
        var r = await (await Admin()).GetAsync("/api/usuarios?" + consulta);
        Assert.True((int)r.StatusCode < 500, $"devolvió {(int)r.StatusCode}");
    }

    [Fact]
    public async Task Ataque_Listado_PaginaMuyAlta_DevuelveVaciaRapido()
    {
        var admin = await Admin(); // el login (PBKDF2) no cuenta en el tiempo medido
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        var r = await admin.GetAsync("/api/usuarios?pagina=1000000&tamano=100");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(0, (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").GetArrayLength());
        Assert.True(reloj.Elapsed < TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Ataque_Listado_PaginasSinRepetidosNiOmitidos()
    {
        var admin = await Admin();
        for (var i = 0; i < 6; i++) await _f.CrearUsuario(admin, $"orden{i}_test", "Clave-larga-1234");
        var vistos = new List<string>();
        for (var p = 1; p <= 4; p++)
        {
            var j = await (await admin.GetAsync($"/api/usuarios?pagina={p}&tamano=2")).Content.ReadFromJsonAsync<JsonElement>();
            foreach (var u in j.GetProperty("items").EnumerateArray()) vistos.Add(u.GetProperty("userName").GetString()!);
        }
        Assert.Equal(7, vistos.Count); // administrador + 6
        Assert.Equal(vistos.Count, vistos.Distinct().Count());
        Assert.Equal(vistos.OrderBy(x => x, StringComparer.Ordinal).ToList(), vistos); // orden estable por nombre
    }

    [Fact]
    public async Task Ataque_Listado_NoExponeClaveNiHash()
    {
        var admin = await Admin();
        await _f.CrearUsuario(admin, "secreto_test", "Clave-larga-1234");
        var cuerpo = await (await admin.GetAsync("/api/usuarios")).Content.ReadAsStringAsync();
        var hash = RupiFactory.Escalar<string>("SELECT password_hash FROM users WHERE user_name='secreto_test'");
        Assert.DoesNotContain("Clave-larga-1234", cuerpo);
        Assert.DoesNotContain(hash, cuerpo);
        Assert.DoesNotContain("password", cuerpo, StringComparison.OrdinalIgnoreCase);
    }
}
