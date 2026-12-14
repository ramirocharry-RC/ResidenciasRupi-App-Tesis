using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Restaurar la sesión al recargar el navegador (F5): GET /api/auth/sesion devuelve usuario y permisos a partir de
/// la cookie HttpOnly (el JavaScript no puede leerla). Datos inventados.</summary>
public class SesionTests : IDisposable
{
    private readonly RupiFactory _f;
    public SesionTests() { RupiFactory.ReiniciarBase(); _f = new RupiFactory(); }
    public void Dispose() => _f.Dispose();

    private static HttpRequestMessage ConCookie(HttpMethod metodo, string url, string token, bool csrf = false)
    {
        var r = new HttpRequestMessage(metodo, url);
        r.Headers.Add("Cookie", $"rupi_token={token}");
        if (csrf) r.Headers.Add("X-Rupi-Csrf", "1");
        return r;
    }

    private async Task<string> TokenDe(string user, string pass)
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = user, password = pass });
        r.EnsureSuccessStatusCode();
        return RupiFactory.TokenDe(r);
    }

    [Fact]
    public async Task SinCookie_Da401()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/auth/sesion")).StatusCode);

    [Fact]
    public async Task ConCookie_DevuelveUsuarioYPermisosDelAdministrador()
    {
        var token = await TokenDe(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var r = await _f.CreateClient().SendAsync(ConCookie(HttpMethod.Get, "/api/auth/sesion", token));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(RupiFactory.AdminUser, j.GetProperty("usuario").GetString());
        Assert.True(j.GetProperty("esAdministrador").GetBoolean());
    }

    [Fact]
    public async Task ConCookie_DeUsuarioDeUnSoloModulo_DevuelveSoloEseModulo()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "solo_caja_ses", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "caja", true, false);
        var token = await TokenDe("solo_caja_ses", "ClaveDePrueba-2026");
        var j = await (await _f.CreateClient().SendAsync(ConCookie(HttpMethod.Get, "/api/auth/sesion", token))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("solo_caja_ses", j.GetProperty("usuario").GetString());
        Assert.False(j.GetProperty("esAdministrador").GetBoolean());
        var m = Assert.Single(j.GetProperty("modulos").EnumerateArray());
        Assert.Equal("caja", m.GetProperty("moduleCode").GetString());
        Assert.False(m.GetProperty("canModify").GetBoolean());
    }

    [Fact]
    public async Task DespuesDeSalir_LaCookieVieja_Da401()
    {
        var token = await TokenDe(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var c = _f.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await c.SendAsync(ConCookie(HttpMethod.Post, "/api/auth/logout", token, csrf: true))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(ConCookie(HttpMethod.Get, "/api/auth/sesion", token))).StatusCode);
    }

    [Fact]
    public async Task UsuarioInactivo_Da401()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "inactivo_ses", "ClaveDePrueba-2026");
        var token = await TokenDe("inactivo_ses", "ClaveDePrueba-2026");
        RupiFactory.Escalar<int>($"UPDATE users SET is_active=false WHERE id={id} RETURNING id");
        Assert.True((int)(await _f.CreateClient().SendAsync(ConCookie(HttpMethod.Get, "/api/auth/sesion", token))).StatusCode is 401 or 403);
    }

    [Fact]
    public async Task TokenFalso_Da401()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().SendAsync(ConCookie(HttpMethod.Get, "/api/auth/sesion", "no.es.un.token"))).StatusCode);
}
