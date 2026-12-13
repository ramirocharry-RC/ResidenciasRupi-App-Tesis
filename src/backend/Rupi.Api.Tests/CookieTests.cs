using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>El token viaja en una cookie HttpOnly (spec E1): el JavaScript de la página no puede leerlo, ni siquiera ante un XSS.</summary>
public class CookieTests : IDisposable
{
    public CookieTests() => RupiFactory.ReiniciarBase();
    public void Dispose() { }

    private static Task<HttpResponseMessage> Login(HttpClient c) =>
        c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });

    private static HttpRequestMessage ConCookie(HttpMethod m, string url, string token, bool csrf)
    {
        var r = new HttpRequestMessage(m, url);
        r.Headers.Add("Cookie", $"rupi_token={token}");
        if (csrf) r.Headers.Add("X-Rupi-Csrf", "1");
        return r;
    }

    [Fact]
    public async Task Login_EntregaElTokenEnCookieHttpOnlySameSiteStrict_YNoEnElCuerpo()
    {
        using var f = new RupiFactory();
        var r = await Login(f.CreateClient());

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var cookie = r.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("rupi_token="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.False((await r.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("token", out _));
    }

    [Fact]
    public async Task Pedido_ConLaCookie_AutenticaSinEncabezadoAuthorization()
    {
        using var f = new RupiFactory();
        var token = RupiFactory.TokenDe(await Login(f.CreateClient()));

        var r = await f.CreateClient().SendAsync(ConCookie(HttpMethod.Get, "/api/prueba/caja", token, csrf: false));

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task Pedido_QueModifica_ConCookieSinEncabezadoAntiCsrf_SeRechaza()
    {
        using var f = new RupiFactory();
        var token = RupiFactory.TokenDe(await Login(f.CreateClient()));
        var c = f.CreateClient();

        var sin = ConCookie(HttpMethod.Post, "/api/prueba/caja", token, csrf: false);
        var con = ConCookie(HttpMethod.Post, "/api/prueba/caja", token, csrf: true);

        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(sin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.SendAsync(con)).StatusCode);
    }

    [Fact]
    public async Task Salir_ConCookie_RevocaElTokenYBorraLaCookie()
    {
        using var f = new RupiFactory();
        var token = RupiFactory.TokenDe(await Login(f.CreateClient()));
        var c = f.CreateClient();

        var salir = await c.SendAsync(ConCookie(HttpMethod.Post, "/api/auth/logout", token, csrf: true));

        Assert.Equal(HttpStatusCode.NoContent, salir.StatusCode);
        var borrada = salir.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("rupi_token="));
        Assert.Contains("expires=", borrada, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(ConCookie(HttpMethod.Get, "/api/prueba/caja", token, csrf: false))).StatusCode);
    }

    [Fact]
    public async Task CookieConTokenFalso_Da401()
    {
        using var f = new RupiFactory();
        var r = await f.CreateClient().SendAsync(ConCookie(HttpMethod.Get, "/api/prueba/caja", "no.es.un.token", csrf: false));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }
}
