using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Toda lista paginada: tamaño de página acotado, orden estable, sin devolver claves y solo para quien tiene permiso.</summary>
public class PaginacionTests : IDisposable
{
    public PaginacionTests() => RupiFactory.ReiniciarBase();
    public void Dispose() { }

    private static async Task<JsonElement> Leer(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<HttpClient> AdminConUsuarios(RupiFactory f, int cantidad)
    {
        var admin = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        for (var i = 1; i <= cantidad; i++) await f.CrearUsuario(admin, $"user_{i:00}", "Clave-larga-12345");
        return admin;
    }

    [Fact]
    public async Task Usuarios_SinParametros_DevuelvePrimeraPaginaDe20ConTotal()
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 25);

        var j = await Leer(await admin.GetAsync("/api/usuarios"));

        Assert.Equal(20, j.GetProperty("items").GetArrayLength());
        Assert.Equal(26, j.GetProperty("total").GetInt32()); // 25 + el administrador
        Assert.Equal(1, j.GetProperty("pagina").GetInt32());
        Assert.Equal(20, j.GetProperty("tamano").GetInt32());
    }

    [Fact]
    public async Task Usuarios_SegundaPagina_TraeElResto_SinRepetirNiSaltearOrdenadosPorNombre()
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 25);

        var p1 = await Leer(await admin.GetAsync("/api/usuarios?pagina=1&tamano=20"));
        var p2 = await Leer(await admin.GetAsync("/api/usuarios?pagina=2&tamano=20"));

        var nombres = p1.GetProperty("items").EnumerateArray().Concat(p2.GetProperty("items").EnumerateArray())
            .Select(x => x.GetProperty("userName").GetString()!).ToList();
        Assert.Equal(26, nombres.Count);
        Assert.Equal(26, nombres.Distinct().Count());
        Assert.Equal(nombres.OrderBy(n => n, StringComparer.Ordinal).ToList(), nombres);
    }

    [Theory]
    [InlineData("tamano=100000", 100)]   // tope: nadie pide la tabla entera
    [InlineData("tamano=0", 1)]
    [InlineData("tamano=-5", 1)]
    public async Task Usuarios_TamanoFueraDeRango_SeAcotaAlLimite(string consulta, int esperado)
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 3);

        var j = await Leer(await admin.GetAsync($"/api/usuarios?{consulta}"));

        Assert.Equal(esperado, j.GetProperty("tamano").GetInt32());
        Assert.True(j.GetProperty("items").GetArrayLength() <= esperado);
    }

    [Theory]
    [InlineData("pagina=0")]
    [InlineData("pagina=-3")]
    [InlineData("pagina=99999999999")]
    [InlineData("pagina=abc")]
    public async Task Usuarios_PaginaInvalida_Da400ConMensaje(string consulta)
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 1);

        var r = await admin.GetAsync($"/api/usuarios?{consulta}");

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Usuarios_PaginaMasAllaDelFinal_DevuelveListaVaciaConElTotal()
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 2);

        var j = await Leer(await admin.GetAsync("/api/usuarios?pagina=50"));

        Assert.Equal(0, j.GetProperty("items").GetArrayLength());
        Assert.Equal(3, j.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Usuarios_NuncaDevuelveLaClaveNiSuHash()
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 2);

        var cuerpo = await (await admin.GetAsync("/api/usuarios")).Content.ReadAsStringAsync();

        Assert.DoesNotContain("password", cuerpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Usuarios_SinSesion_Da401_YSinSerAdministrador_Da403()
    {
        using var f = new RupiFactory();
        var admin = await AdminConUsuarios(f, 1);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.CreateClient().GetAsync("/api/usuarios")).StatusCode);

        var comun = await f.ClienteConSesion("user_01", "Clave-larga-12345");
        Assert.Equal(HttpStatusCode.Forbidden, (await comun.GetAsync("/api/usuarios")).StatusCode);
        Assert.NotNull(admin);
    }
}
