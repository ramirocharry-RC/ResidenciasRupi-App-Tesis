using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Defectos de la matriz ASVS (QA): salir invalida el token, PBKDF2 con 210 000 iteraciones y eventos de seguridad registrados.</summary>
public class SeguridadAsvsTests : IDisposable
{
    public SeguridadAsvsTests() => RupiFactory.ReiniciarBase();
    public void Dispose() { }

    private sealed class Registro : ILoggerProvider, ILogger
    {
        public readonly List<string> Mensajes = [];
        public ILogger CreateLogger(string categoria) => categoria == "Rupi.Seguridad" ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
        public IDisposable? BeginScope<TState>(TState estado) where TState : notnull => null;
        public bool IsEnabled(LogLevel nivel) => true;
        public void Log<TState>(LogLevel nivel, EventId id, TState estado, Exception? ex, Func<TState, Exception?, string> f)
        { lock (Mensajes) Mensajes.Add($"{nivel}: {f(estado, ex)}"); }
        public void Dispose() { }
    }

    [Fact]
    public async Task HU01_AlSalir_ElTokenYaNoSirve()
    {
        using var f = new RupiFactory();
        var admin = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/prueba/caja")).StatusCode);

        var salir = await admin.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, salir.StatusCode);

        // El mismo token, antes válido por 60 minutos, ahora se rechaza en el servidor.
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/prueba/caja")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.PostAsJsonAsync("/api/usuarios", new { userName = "x_test", password = "Clave-larga-12345" })).StatusCode);
    }

    [Fact]
    public async Task HU01_AlSalir_OtraSesionDelMismoUsuarioSigueValida()
    {
        using var f = new RupiFactory();
        var a = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var b = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        await a.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.OK, (await b.GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task HU01_Salir_SinSesion_Da401()
    {
        using var f = new RupiFactory();
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.CreateClient().PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Fact]
    public async Task HU01_ContrasenaGuardada_UsaPbkdf2ConAlMenos210000Iteraciones()
    {
        using var f = new RupiFactory();
        var admin = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        await f.CrearUsuario(admin, "iter_test", "Clave-larga-12345");

        var hash = Convert.FromBase64String(RupiFactory.Escalar<string>("SELECT password_hash FROM users WHERE user_name = 'iter_test'"));
        Assert.Equal(0x01, hash[0]); // formato v3 de ASP.NET Core Identity (PBKDF2)
        var iteraciones = (hash[5] << 24) | (hash[6] << 16) | (hash[7] << 8) | hash[8];
        Assert.True(iteraciones >= 210_000, $"iteraciones = {iteraciones}");
    }

    [Fact]
    public async Task HU01_Ingresa_ConHashViejoDe100000_LoActualizaA210000()
    {
        using var f = new RupiFactory();
        var admin = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        await f.CrearUsuario(admin, "viejo_test", "Clave-larga-12345");
        var viejo = new Microsoft.AspNetCore.Identity.PasswordHasher<Rupi.Api.Datos.Usuario>(
            Microsoft.Extensions.Options.Options.Create(new Microsoft.AspNetCore.Identity.PasswordHasherOptions { IterationCount = 100_000 }))
            .HashPassword(new Rupi.Api.Datos.Usuario(), "Clave-larga-12345");
        using (var cn = new Npgsql.NpgsqlConnection(RupiFactory.Conexion))
        {
            cn.Open();
            using var cmd = new Npgsql.NpgsqlCommand("UPDATE users SET password_hash = @h WHERE user_name = 'viejo_test'", cn);
            cmd.Parameters.AddWithValue("h", viejo);
            cmd.ExecuteNonQuery();
        }

        var r = await f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = "viejo_test", password = "Clave-larga-12345" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        var hash = Convert.FromBase64String(RupiFactory.Escalar<string>("SELECT password_hash FROM users WHERE user_name = 'viejo_test'"));
        Assert.True(((hash[5] << 24) | (hash[6] << 16) | (hash[7] << 8) | hash[8]) >= 210_000);
    }

    [Fact]
    public async Task HU01_LoginFallido_Y401_Y403_Y429_QuedanRegistradosComoEventosDeSeguridad()
    {
        var reg = new Registro();
        using var f0 = new RupiFactory();
        using var f = f0.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddLogging(l => l.AddProvider(reg))));
        var c = f.CreateClient();

        await c.PostAsJsonAsync("/api/auth/login", new { userName = "fantasma\nINYECTADO", password = "mala-clave-12345" });   // login fallido
        await c.GetAsync("/api/prueba/caja");                                                                            // 401
        var admin = f0.CreateClient();
        var login = await admin.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });
        var token = (await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("token").GetString();
        var cliente = f.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var creado = await cliente.PostAsJsonAsync("/api/usuarios", new { userName = "sin_permiso", password = "Clave-larga-12345" });
        var id = (await creado.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetInt32();
        var sinPermiso = await f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = "sin_permiso", password = "Clave-larga-12345" });
        var tokenSin = (await sinPermiso.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("token").GetString();
        var c2 = f.CreateClient();
        c2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenSin);
        await c2.PostAsJsonAsync("/api/usuarios", new { userName = "otro_test", password = "Clave-larga-12345" });              // 403
        for (var i = 0; i < 6; i++)                                                                                           // 429
            await c.PostAsJsonAsync("/api/auth/login", new { userName = "x", password = "y" });

        string[] m; lock (reg.Mensajes) m = [.. reg.Mensajes];
        Assert.Contains(m, x => x.Contains("login_fallido"));
        Assert.Contains(m, x => x.Contains("estado=401"));
        Assert.Contains(m, x => x.Contains("estado=403"));
        Assert.Contains(m, x => x.Contains("estado=429"));
        Assert.DoesNotContain(m, x => x.Contains('\n') || x.Contains("mala-clave-12345") || x.Contains("Clave-larga-12345")); // sin inyección de líneas ni claves
        Assert.True(id > 0);
    }
}
