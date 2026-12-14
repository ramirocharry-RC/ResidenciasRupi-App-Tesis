using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Pruebas de seguridad de HU01 escritas por QA (Murat, 13/12): token falsificado o vencido, inyección SQL,
/// mensaje genérico, escalada de privilegios, permisos revocados y secretos en respuestas. Datos inventados.
/// </summary>
public class SeguridadQaTests : IDisposable
{
    private readonly RupiFactory _f;

    public SeguridadQaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private static string TokenCon(string clave, string alg, int sub, DateTime vence)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
        var t = new JwtSecurityToken(claims: [new Claim("sub", sub.ToString())], notBefore: vence.AddHours(-2), expires: vence,
            signingCredentials: new SigningCredentials(key, alg));
        return new JwtSecurityTokenHandler().WriteToken(t);
    }

    private HttpClient ConToken(string token)
    {
        var c = _f.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    // ---- Autenticación del token ----
    [Fact]
    public async Task QA_HU01_SinToken_ApiDeUsuarios_Devuelve401()
    {
        var c = _f.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/usuarios", new { userName = "x_test", password = "Clave-larga-1234" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PutAsJsonAsync("/api/usuarios/1/permisos", new[] { new { moduleCode = "caja", canView = true, canModify = true } })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task QA_HU01_TokenFirmadoConOtraClave_Devuelve401()
    {
        var falso = TokenCon("otra-clave-distinta-de-32-caracteres-o-mas-xxxxx", SecurityAlgorithms.HmacSha256, 1, DateTime.UtcNow.AddHours(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await ConToken(falso).GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task QA_HU01_TokenVencido_Devuelve401()
    {
        var vencido = TokenCon(RupiFactory.ClaveJwt, SecurityAlgorithms.HmacSha256, 1, DateTime.UtcNow.AddHours(-1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await ConToken(vencido).GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task QA_HU01_TokenSinFirmaAlgNone_Devuelve401()
    {
        static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        var none = $"{B64("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{B64($"{{\"sub\":\"1\",\"exp\":{exp}}}")}.";
        Assert.Equal(HttpStatusCode.Unauthorized, (await ConToken(none).GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task QA_HU01_TokenValidoDeUsuarioInexistente_Devuelve401()
    {
        var token = TokenCon(RupiFactory.ClaveJwt, SecurityAlgorithms.HmacSha256, 99999, DateTime.UtcNow.AddHours(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await ConToken(token).GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task QA_HU01_UsuarioInactivadoConTokenVigente_Devuelve401()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "inactivo_test", "Clave-larga-1234");
        await _f.Permisos(admin, id, "caja", true, false);
        var c = await _f.ClienteConSesion("inactivo_test", "Clave-larga-1234");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/prueba/caja")).StatusCode);

        RupiFactory.Escalar<int>($"WITH u AS (UPDATE users SET is_active=false WHERE id={id} RETURNING 1) SELECT count(*) FROM u");

        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/prueba/caja")).StatusCode);
    }

    // ---- Permisos en el servidor ----
    [Fact]
    public async Task QA_HU01_PermisoRevocadoPorAdmin_RigeDeInmediatoConElMismoToken()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "revoca_test", "Clave-larga-1234");
        await _f.Permisos(admin, id, "caja", true, true);
        var c = await _f.ClienteConSesion("revoca_test", "Clave-larga-1234");
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsync("/api/prueba/caja", null)).StatusCode);

        await _f.Permisos(admin, id, "caja", true, false);

        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/prueba/caja", null)).StatusCode);
    }

    [Fact]
    public async Task QA_HU01_UsuarioNoAdmin_AsignarsePermisosASiMismo_Devuelve403()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "escala_test", "Clave-larga-1234");
        var c = await _f.ClienteConSesion("escala_test", "Clave-larga-1234");

        var r = await c.PutAsJsonAsync($"/api/usuarios/{id}/permisos", new[] { new { moduleCode = "caja", canView = true, canModify = true } });

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM user_module_permissions WHERE user_id={id}"));
    }

    [Fact]
    public async Task QA_HU01_AdminCreaUsuarioConIsAdminEnElCuerpo_NoSeEscalaAAdministrador()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "masa_test", password = "Clave-larga-1234", isAdmin = true, is_admin = true });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM users WHERE user_name='masa_test' AND is_admin"));
    }

    [Fact]
    public async Task QA_HU01_PermisosConModuloVacioONuloOMuyLargo_Devuelve400SinGuardar()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var id = await _f.CrearUsuario(admin, "modulo_test", "Clave-larga-1234");
        foreach (var modulo in new string?[] { "", null, new string('m', 500) })
        {
            var r = await admin.PutAsJsonAsync($"/api/usuarios/{id}/permisos", new[] { new { moduleCode = modulo, canView = true, canModify = false } });
            Assert.True((int)r.StatusCode is >= 400 and < 500, $"módulo '{modulo?.Length}' devolvió {(int)r.StatusCode}");
        }
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM user_module_permissions WHERE user_id={id}"));
    }

    // ---- Login: mensaje genérico, inyección, entradas hostiles ----
    [Fact]
    public async Task QA_HU01_Login_UsuarioInexistenteYPasswordMala_MismoEstadoYMismoCuerpoExacto()
    {
        var c = _f.CreateClient();
        var a = await c.PostAsJsonAsync("/api/auth/login", new { userName = "no_existe", password = "cualquiera-123456" });
        var b = await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = "incorrecta-123456" });

        Assert.Equal(HttpStatusCode.Unauthorized, a.StatusCode);
        Assert.Equal(a.StatusCode, b.StatusCode);
        Assert.Equal(await a.Content.ReadAsStringAsync(), await b.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("' OR '1'='1", "' OR '1'='1")]
    [InlineData("admin_test'--", "x")]
    [InlineData("admin_test\"; DROP TABLE users;--", "x")]
    [InlineData("admin_test", "' OR 1=1 --")]
    public async Task QA_HU01_Login_InyeccionSql_Devuelve401YLaTablaIntacta(string user, string pass)
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = user, password = pass });

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM users"));
    }

    [Fact]
    public async Task QA_HU01_CrearUsuario_NombreConComillasYSql_SeTrataComoTextoYNoRompe()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "a'; DROP TABLE users;--", password = "Clave-larga-1234" });

        Assert.True((int)r.StatusCode < 500, $"devolvió {(int)r.StatusCode}");
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM information_schema.tables WHERE table_name='users'"));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"userName\":null,\"password\":null}")]
    [InlineData("{\"userName\":123,\"password\":true}")]
    [InlineData("no es json")]
    public async Task QA_HU01_Login_CuerpoMalformado_NoDevuelve500(string cuerpo)
    {
        var r = await _f.CreateClient().PostAsync("/api/auth/login", new StringContent(cuerpo, Encoding.UTF8, "application/json"));
        Assert.True((int)r.StatusCode is >= 400 and < 500, $"devolvió {(int)r.StatusCode}");
    }

    [Fact]
    public async Task QA_HU01_Login_CamposGigantes_NoDevuelve500()
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = new string('u', 100_000), password = new string('p', 100_000) });
        Assert.True((int)r.StatusCode is >= 400 and < 500, $"devolvió {(int)r.StatusCode}");
    }

    // ---- Fuerza bruta ----
    [Fact]
    public async Task QA_HU01_FuerzaBruta_DespuesDe5FallosLaPasswordCorrectaTambienSeRechaza429()
    {
        var c = _f.CreateClient();
        for (var i = 0; i < 5; i++)
            await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = $"intento-{i}-xxxxxx" });

        var correcta = await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });

        Assert.Equal(HttpStatusCode.TooManyRequests, correcta.StatusCode);
        Assert.DoesNotContain("token", await correcta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task QA_HU01_FuerzaBruta_RafagaDe50Intentos_SoloPasan5()
    {
        var c = _f.CreateClient();
        var estados = new List<HttpStatusCode>();
        for (var i = 0; i < 50; i++)
            estados.Add((await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = $"x-{i}-xxxxxxxxxx" })).StatusCode);

        Assert.Equal(5, estados.Count(e => e == HttpStatusCode.Unauthorized));
        Assert.Equal(45, estados.Count(e => e == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task QA_HU01_FuerzaBruta_CabeceraXForwardedForFalsa_NoEvitaElLimite()
    {
        var c = _f.CreateClient();
        var estados = new List<HttpStatusCode>();
        for (var i = 0; i < 8; i++)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { userName = "x", password = "y" }) };
            req.Headers.Add("X-Forwarded-For", $"10.0.0.{i}");
            estados.Add((await c.SendAsync(req)).StatusCode);
        }
        Assert.Contains(HttpStatusCode.TooManyRequests, estados);
    }

    // ---- Secretos en respuestas ----
    [Fact]
    public async Task QA_HU01_Respuestas_NoExponenElHashNiLaContrasena()
    {
        var c = _f.CreateClient();
        var login = await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = RupiFactory.AdminPass });
        var cuerpo = await login.Content.ReadAsStringAsync();
        Assert.DoesNotContain(RupiFactory.AdminPass, cuerpo);
        Assert.DoesNotContain("password", cuerpo, StringComparison.OrdinalIgnoreCase);
        var hash = RupiFactory.Escalar<string>($"SELECT password_hash FROM users WHERE user_name='{RupiFactory.AdminUser}'");
        Assert.NotEqual(RupiFactory.AdminPass, hash);
        Assert.DoesNotContain(hash, cuerpo);
    }

    [Fact]
    public async Task QA_HU01_AuditLog_NoGuardaContrasenasNiHashes()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        await _f.CrearUsuario(admin, "audit_test", "Clave-larga-1234");
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE detail ILIKE '%Clave-larga-1234%' OR detail ILIKE '%password%'"));
    }
}
