using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Rupi.Api.Tests.Support;

/// <summary>API real contra PostgreSQL real de prueba (schema.sql cargado desde cero). Datos inventados.</summary>
public class RupiFactory : WebApplicationFactory<Program>
{
    public static readonly string Conexion = Environment.GetEnvironmentVariable("ConnectionStrings__Test")
        ?? "Host=localhost;Port=5432;Database=rupi_test;Username=postgres;Password=test";

    public const string ClaveJwt = "clave-de-prueba-solo-para-tests-0123456789-0123456789";
    public const string AdminUser = "admin_test";
    public const string AdminPass = "Admin-test-1";

    public RupiFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Rupi", Conexion);
        Environment.SetEnvironmentVariable("Jwt__Key", ClaveJwt);
        Environment.SetEnvironmentVariable("Rupi__AdminUser", AdminUser);
        Environment.SetEnvironmentVariable("Rupi__AdminPassword", AdminPass);
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.ConfigureServices(s => s.AddControllers().AddApplicationPart(typeof(CajaDePruebaController).Assembly));

    /// <summary>Recrea el esquema desde src/db/schema.sql (base vacía).</summary>
    public static void ReiniciarBase()
    {
        var raiz = AppContext.BaseDirectory;
        while (raiz != null && !File.Exists(Path.Combine(raiz, "src", "db", "schema.sql")))
            raiz = Path.GetDirectoryName(raiz);
        var sql = File.ReadAllText(Path.Combine(raiz!, "src", "db", "schema.sql"));
        using var cn = new NpgsqlConnection(Conexion);
        cn.Open();
        using var cmd = new NpgsqlCommand("DROP SCHEMA public CASCADE; CREATE SCHEMA public;\n" + sql, cn);
        cmd.ExecuteNonQuery();
    }

    public static T Escalar<T>(string sql)
    {
        using var cn = new NpgsqlConnection(Conexion);
        cn.Open();
        using var cmd = new NpgsqlCommand(sql, cn);
        return (T)Convert.ChangeType(cmd.ExecuteScalar()!, typeof(T));
    }

    public async Task<HttpClient> ClienteConSesion(string user, string pass)
    {
        var c = CreateClient();
        var r = await c.PostAsJsonAsync("/api/auth/login", new { userName = user, password = pass });
        r.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenDe(r));
        return c;
    }

    /// <summary>El token ya no viaja en el cuerpo: sale de la cookie HttpOnly rupi_token de la respuesta de login.</summary>
    public static string TokenDe(HttpResponseMessage login)
    {
        var cookie = login.Headers.GetValues("Set-Cookie").First(x => x.StartsWith("rupi_token=", StringComparison.Ordinal));
        return cookie["rupi_token=".Length..].Split(';')[0];
    }

    public async Task<int> CrearUsuario(HttpClient admin, string user, string pass)
    {
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = user, password = pass });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetInt32();
    }

    public async Task Permisos(HttpClient admin, int userId, string modulo, bool ver, bool modificar)
    {
        var r = await admin.PutAsJsonAsync($"/api/usuarios/{userId}/permisos",
            new[] { new { moduleCode = modulo, canView = ver, canModify = modificar } });
        r.EnsureSuccessStatusCode();
    }
}
