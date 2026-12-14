using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Rupi.Api.Datos;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Robustez ante uso hostil: errores sin filtrar detalles, límites de peticiones y login sin pistas.</summary>
public class RobustezTests : IDisposable
{
    private readonly List<string> _variables = [];

    public RobustezTests() => RupiFactory.ReiniciarBase();

    private void Entorno(string nombre, string valor)
    {
        Environment.SetEnvironmentVariable(nombre, valor);
        _variables.Add(nombre);
    }

    public void Dispose() { foreach (var v in _variables) Environment.SetEnvironmentVariable(v, null); }

    [Fact]
    public async Task Api_ErrorInesperado_Devuelve500AmableSinDetallesInternos()
    {
        using var f = new RupiFactory();
        var r = await f.CreateClient().GetAsync("/api/prueba/falla");
        var cuerpo = await r.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode);
        Assert.Contains("Ocurrió un error inesperado", cuerpo);
        Assert.DoesNotContain("detalle-interno-secreto", cuerpo);
        Assert.DoesNotContain("password_hash", cuerpo);
        Assert.False(string.IsNullOrEmpty(JsonDocument.Parse(cuerpo).RootElement.GetProperty("codigo").GetString()));
    }

    [Fact]
    public async Task Api_MasPeticionesQueElLimiteGlobal_Devuelve429ConMensaje()
    {
        Entorno("Rupi__LimiteGlobalPorMinuto", "4");
        using var f = new RupiFactory();
        var c = f.CreateClient();
        for (var i = 0; i < 4; i++) Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/estado")).StatusCode);

        var r = await c.GetAsync("/api/estado");

        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        Assert.Contains("Demasiados intentos", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Api_DetrasDeProxy_LimitaPorIpDelCliente_NoPorLaIpDelProxy()
    {
        Entorno("Rupi__ConfiarEnProxy", "true");
        using var f = new RupiFactory();
        var c = f.CreateClient();
        HttpRequestMessage Login(string ip)
        {
            var m = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { userName = "x", password = "y" }) };
            m.Headers.Add("X-Forwarded-For", ip);
            return m;
        }
        for (var i = 0; i < 5; i++) await c.SendAsync(Login("203.0.113.10"));

        Assert.Equal(HttpStatusCode.TooManyRequests, (await c.SendAsync(Login("203.0.113.10"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(Login("203.0.113.99"))).StatusCode);
    }

    [Fact]
    public async Task HU01a_IntentaIngresar_UsuarioInexistente_VerificaIgualUnHash()
    {
        var verificaciones = 0;
        using var f = new RupiFactory().WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            s.AddScoped<IPasswordHasher<Usuario>>(_ => new ContadorDeHash(() => verificaciones++));
        }));
        var r = await f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = "no_existe", password = "cualquiera-12345" });

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal(1, verificaciones); // mismo trabajo que con un usuario real: no se puede deducir si el usuario existe por el tiempo
    }

    private sealed class ContadorDeHash(Action alVerificar) : IPasswordHasher<Usuario>
    {
        public string HashPassword(Usuario user, string password) => "hash";
        public PasswordVerificationResult VerifyHashedPassword(Usuario user, string hashedPassword, string providedPassword)
        {
            alVerificar();
            return PasswordVerificationResult.Failed;
        }
    }
}
