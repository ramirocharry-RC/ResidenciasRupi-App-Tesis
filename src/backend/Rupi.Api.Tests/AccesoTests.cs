using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU01 (acceso): un test por criterio, con los nombres del plan (docs/testing).</summary>
public class AccesoTests : IDisposable
{
    private readonly RupiFactory _f;

    public AccesoTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    
    public void Dispose() => _f.Dispose();

    private async Task<(HttpClient admin, RupiFactory f)> Admin()
    {
        var f = _f;
        return (await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass), f);
    }

    // ---- HU01a Iniciar sesión
    [Fact]
    public async Task HU01a_IngresaCredencialesCorrectas_UsuarioCreado_AccedeSusModulosPermitidos()
    {
        var (admin, f) = await Admin();
        var id = await f.CrearUsuario(admin, "lectura_test", "Lectura-test-1");
        await f.Permisos(admin, id, "caja", true, false);

        var r = await f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = "lectura_test", password = "Lectura-test-1" });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(j.GetProperty("token").GetString()));
        var modulos = j.GetProperty("modulos").EnumerateArray().ToList();
        Assert.Single(modulos);
        Assert.Equal("caja", modulos[0].GetProperty("moduleCode").GetString());
    }

    [Fact]
    public async Task HU01a_IntentaIngresar_CredencialesIncorrectas_VeErrorGenericoNo()
    {
        var c = _f.CreateClient();
        var mala = await c.PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = "incorrecta" });
        var inexistente = await c.PostAsJsonAsync("/api/auth/login", new { userName = "no_existe", password = "incorrecta" });

        Assert.Equal(HttpStatusCode.Unauthorized, mala.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(await mala.Content.ReadAsStringAsync(), await inexistente.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HU01a_Abre_UsuarioSinPermisoSobre_VeSinAcceso()
    {
        var (admin, f) = await Admin();
        await f.CrearUsuario(admin, "sinpermisos_test", "Sinperm-test-1");
        var u = await f.ClienteConSesion("sinpermisos_test", "Sinperm-test-1");

        Assert.Equal(HttpStatusCode.Forbidden, (await u.GetAsync("/api/prueba/caja")).StatusCode);
    }

    // ---- HU01b Crear usuarios
    [Fact]
    public async Task HU01b_CreaUsuarioNombreNuevo_Administrador_QuedaCreadoSinPermisos()
    {
        var (admin, _) = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "nuevo_test", password = "Nuevo-test-12" });

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM users WHERE user_name='nuevo_test' AND password_hash <> 'Nuevo-test-12'"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM user_module_permissions p JOIN users u ON u.id=p.user_id WHERE u.user_name='nuevo_test'"));
    }

    [Fact]
    public async Task HU01b_Crea_NombreUsuarioExistente_RechazaMensaje()
    {
        var (admin, f) = await Admin();
        await f.CrearUsuario(admin, "repetido_test", "Repetido-test-1");
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "repetido_test", password = "Repetido-test-1" });

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("ya existe", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HU01b_IntentaCrearUsuarios_UsuarioNoAdministrador_BackendRechaza()
    {
        var (admin, f) = await Admin();
        var id = await f.CrearUsuario(admin, "comun_test", "Comun-test-12");
        await f.Permisos(admin, id, "caja", true, true);
        var u = await f.ClienteConSesion("comun_test", "Comun-test-12");

        Assert.Equal(HttpStatusCode.Forbidden, (await u.PostAsJsonAsync("/api/usuarios", new { userName = "otro_test", password = "Otro-test-123" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await u.PutAsJsonAsync($"/api/usuarios/{id}/permisos", Array.Empty<object>())).StatusCode);
    }

    [Fact]
    public async Task HU01b_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var (admin, _) = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "cartel_test", password = "Cartel-test-1" });
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains("cartel_test", j.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='users' AND action='crear' AND detail LIKE '%cartel_test%'"));
    }

    [Fact]
    public async Task HU01b_Crea_UserName20Caracteres_Acepta21Rechaza()
    {
        var (admin, _) = await Admin();
        var r20 = await admin.PostAsJsonAsync("/api/usuarios", new { userName = new string('a', 20), password = "Veinte-test-12" });
        var r21 = await admin.PostAsJsonAsync("/api/usuarios", new { userName = new string('b', 21), password = "Veintiuno-test-1" });

        Assert.Equal(HttpStatusCode.Created, r20.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, r21.StatusCode);
    }

    [Fact]
    public async Task HU01b_CreaUsuario_ContrasenaNoCumpleReglas_FormularioRechazaBackendTambien()
    {
        var (admin, _) = await Admin();
        var r = await admin.PostAsJsonAsync("/api/usuarios", new { userName = "debil_test", password = "corta" });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM users WHERE user_name='debil_test'"));
    }

    // ---- HU01c Permisos por módulo
    [Fact]
    public async Task HU01c_MarcaVerModificarModulo_Administrador_PermisosQuedanActualizados()
    {
        var (admin, f) = await Admin();
        var id = await f.CrearUsuario(admin, "perm_test", "Perm-test-123");
        await f.Permisos(admin, id, "caja", true, true);
        await f.Permisos(admin, id, "caja", true, false);

        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM user_module_permissions WHERE user_id={id} AND module_code='caja' AND can_view AND NOT can_modify"));
    }

    [Fact]
    public async Task HU01c_IntentaModificar_UsuarioSoloVer_BackendRechaza()
    {
        var (admin, f) = await Admin();
        var id = await f.CrearUsuario(admin, "solover_test", "Solover-test-1");
        await f.Permisos(admin, id, "caja", true, false);
        var u = await f.ClienteConSesion("solover_test", "Solover-test-1");

        Assert.Equal(HttpStatusCode.OK, (await u.GetAsync("/api/prueba/caja")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await u.PostAsync("/api/prueba/caja", null)).StatusCode);
    }

    [Fact]
    public async Task HU01c_LlamaApiModulo_UsuarioSinPermiso_RecibeRechazoAunqueNoPaseInterfaz()
    {
        var anonimo = _f.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/prueba/caja")).StatusCode);

        var (admin, f) = await Admin();
        await f.CrearUsuario(admin, "nada_test", "Nada-test-123");
        var u = await f.ClienteConSesion("nada_test", "Nada-test-123");
        Assert.Equal(HttpStatusCode.Forbidden, (await u.GetAsync("/api/prueba/caja")).StatusCode);
    }

    [Fact]
    public async Task HU01c_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var (admin, f) = await Admin();
        var id = await f.CrearUsuario(admin, "cartelp_test", "Cartelp-test-1");
        var r = await admin.PutAsJsonAsync($"/api/usuarios/{id}/permisos", new[] { new { moduleCode = "caja", canView = true, canModify = false } });
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains("cartelp_test", j.GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='user_module_permissions'"));
    }
}
