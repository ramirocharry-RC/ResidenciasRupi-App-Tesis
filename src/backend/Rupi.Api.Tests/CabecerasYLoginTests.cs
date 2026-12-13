using System.Net;
using System.Net.Http.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Encabezados de seguridad en toda respuesta (hallazgos de ZAP) y login sin distinguir mayúsculas.</summary>
public class CabecerasYLoginTests : IDisposable
{
    public CabecerasYLoginTests() => RupiFactory.ReiniciarBase();
    public void Dispose() { }

    [Theory]
    [InlineData("/api/estado")]
    [InlineData("/api/usuarios/9999")]            // ruta inexistente: el 404 también lleva los encabezados
    public async Task Api_Respuesta_LlevaEncabezadosDeSeguridad(string ruta)
    {
        using var f = new RupiFactory();
        var r = await f.CreateClient().GetAsync(ruta);

        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("same-origin", r.Headers.GetValues("Cross-Origin-Resource-Policy").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", r.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("frame-ancestors 'none'", r.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Contains("no-store", r.Headers.GetValues("Cache-Control").Single());
    }

    [Fact]
    public async Task HU01a_Ingresa_ConElUsuarioEnMayusculas_EsElMismoUsuario()
    {
        using var f = new RupiFactory();
        var r = await f.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { userName = RupiFactory.AdminUser.ToUpperInvariant(), password = RupiFactory.AdminPass });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task HU01a_Ingresa_ConEspaciosAlrededorDelUsuario_EsElMismoUsuario()
    {
        using var f = new RupiFactory();
        var r = await f.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { userName = $"  {RupiFactory.AdminUser}  ", password = RupiFactory.AdminPass });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }
}
