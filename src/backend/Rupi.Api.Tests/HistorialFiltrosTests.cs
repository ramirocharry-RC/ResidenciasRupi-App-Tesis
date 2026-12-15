using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Los filtros del historial se eligen por nombre: GET /api/audit-log/filters devuelve usuarios y residencias
/// (solo id y nombre) para quien tiene "ver" en auditoría, sin exigirle permisos de Usuarios ni de Residencias. Datos inventados.</summary>
public class HistorialFiltrosTests : IDisposable
{
    private readonly RupiFactory _f;
    public HistorialFiltrosTests() { RupiFactory.ReiniciarBase(); _f = new RupiFactory(); }
    public void Dispose() => _f.Dispose();
    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    [Fact]
    public async Task Filtros_DevuelveUsuariosYResidenciasPorNombre_SinDatosSensibles()
    {
        var admin = await Admin();
        RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia filtro B','residencia',true) RETURNING id");
        RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia filtro A','residencia',false) RETURNING id");
        await _f.CrearUsuario(admin, "operador_filtro", "ClaveDePrueba-2026");

        var r = await admin.GetAsync("/api/audit-log/filters");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var texto = await r.Content.ReadAsStringAsync();
        var j = JsonDocument.Parse(texto).RootElement;
        var usuarios = j.GetProperty("usuarios").EnumerateArray().Select(u => u.GetProperty("nombre").GetString()).ToList();
        Assert.Contains("operador_filtro", usuarios);
        Assert.Contains(RupiFactory.AdminUser, usuarios);
        Assert.Equal(usuarios.OrderBy(x => x, StringComparer.OrdinalIgnoreCase), usuarios);
        var residencias = j.GetProperty("residencias").EnumerateArray().Select(u => u.GetProperty("nombre").GetString()).ToList();
        Assert.Equal(new[] { "Residencia filtro A", "Residencia filtro B" }, residencias); // activas e inactivas: el historial las conserva
        Assert.DoesNotContain("password", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Filtros_ConVerEnAuditoria_SinSerAdministrador_Funciona()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "auditor_filtro", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "auditoria", true, false);
        var auditor = await _f.ClienteConSesion("auditor_filtro", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await auditor.GetAsync("/api/audit-log/filters")).StatusCode);
    }

    [Fact]
    public async Task Filtros_SinPermisoDeAuditoria_Da403_YSinSesion401()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "cajero_filtro", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "caja", true, true);
        var cajero = await _f.ClienteConSesion("cajero_filtro", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.Forbidden, (await cajero.GetAsync("/api/audit-log/filters")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/audit-log/filters")).StatusCode);
    }
}
