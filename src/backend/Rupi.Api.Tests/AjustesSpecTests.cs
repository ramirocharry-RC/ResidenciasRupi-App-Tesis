using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rupi.Api.Servicios;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Ajustes pedidos por la spec E1 (decisión del ingeniero jefe 13/12): contraseña, límite de intentos, token y transacción.</summary>
public class AjustesSpecTests : IDisposable
{
    private readonly RupiFactory _f;

    public AjustesSpecTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    [Theory]
    [InlineData("Abcdefg-123", HttpStatusCode.BadRequest)]      // 11 caracteres
    [InlineData("Abcdefg-1234", HttpStatusCode.Created)]        // 12 caracteres
    [InlineData("Solo-letras-largas", HttpStatusCode.Created)]  // sin números: la spec solo pide largo y no ser común
    [InlineData("password1234", HttpStatusCode.BadRequest)]     // clave común
    [InlineData("PASSWORD1234", HttpStatusCode.BadRequest)]     // clave común, sin distinguir mayúsculas
    public async Task HU01b_CreaUsuario_ContrasenaDe12Caracteres_SinClavesComunes(string clave, HttpStatusCode esperado)
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "clave_test", password = clave });
        Assert.Equal(esperado, r.StatusCode);
    }

    [Fact]
    public async Task HU01a_IntentaIngresar_MasDe5VecesPorMinuto_Devuelve429ConMensaje()
    {
        var c = _f.CreateClient();
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/auth/login", new { userName = "x", password = "y" })).StatusCode);

        var sexto = await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });

        Assert.Equal(HttpStatusCode.TooManyRequests, sexto.StatusCode);
        Assert.Contains("Demasiados intentos", await sexto.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HU01a_IniciaSesion_TokenGenerado_VenceA60Minutos()
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });
        var token = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        var vence = new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;

        var minutos = (vence - DateTime.UtcNow).TotalMinutes;
        Assert.InRange(minutos, 59, 60.5);
    }

    [Fact]
    public async Task HU01b_Crea_FallaElRegistroDeAuditoria_NoQuedaElUsuario()
    {
        using var scope = _f.Services.CreateScope();
        var servicio = scope.ServiceProvider.GetRequiredService<UsuarioService>();

        // El actor 99999 no existe: la fila de auditoría viola la clave foránea.
        await Assert.ThrowsAnyAsync<Exception>(() => servicio.Crear(99999, "atomico_test", "Atomico-test-1234"));

        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM users WHERE user_name='atomico_test'"));
    }
}
