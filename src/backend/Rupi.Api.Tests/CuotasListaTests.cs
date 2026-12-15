using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU07a (pantalla de cuotas): GET /api/fees?period=... lista las cuotas de un mes con el residente. Datos inventados.</summary>
public class CuotasListaTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _hab;
    private int _camas;

    public CuotasListaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        var u = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo lista','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({u},'H1','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private int Residente(string nombre, string apellido)
    {
        var r = RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('{nombre}','{apellido}',1000,true) RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({r},{cama},'2027-01-01') RETURNING id");
        return r;
    }
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Lista_SoloLasCuotasDelMes_ConResidenteConceptoImporteVencimientoYEstado()
    {
        var admin = await Admin();
        Residente("Beto", "Zeta"); Residente("Ana", "Álvarez");
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-04-01" });
        var j = await Json(await admin.GetAsync("/api/fees?period=2027-03-01"));
        Assert.Equal(2, j.GetProperty("total").GetInt32());
        var items = j.GetProperty("items");
        Assert.Equal("Álvarez, Ana", items[0].GetProperty("residentName").GetString());
        Assert.Equal("Zeta, Beto", items[1].GetProperty("residentName").GetString());
        Assert.Equal("Alquiler mensual / Marzo", items[0].GetProperty("concept").GetString());
        Assert.Equal(1000m, items[0].GetProperty("amount").GetDecimal());
        Assert.Equal("2027-03-10", items[0].GetProperty("dueDate").GetString());
        Assert.Equal("pendiente", items[0].GetProperty("status").GetString());
        Assert.True(items[0].GetProperty("id").GetInt32() > 0);
    }

    [Fact]
    public async Task Lista_CualquierDiaDelMesSirve_YUnMesSinCuotasDevuelveListaVacia()
    {
        var admin = await Admin();
        Residente("Ana", "Demo");
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        Assert.Equal(1, (await Json(await admin.GetAsync("/api/fees?period=2027-03-17"))).GetProperty("total").GetInt32());
        var vacio = await Json(await admin.GetAsync("/api/fees?period=2027-05-01"));
        Assert.Equal(0, vacio.GetProperty("total").GetInt32());
        Assert.Equal(0, vacio.GetProperty("items").GetArrayLength());
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1999-12-01")]
    [InlineData("2101-01-01")]
    [InlineData("2027-13-01")]
    public async Task Lista_PeriodoFaltanteOInvalido_400ConElMensaje(string periodo)
    {
        var admin = await Admin();
        var r = await admin.GetAsync(periodo == "" ? "/api/fees" : $"/api/fees?period={periodo}");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await Json(r);
        Assert.False(string.IsNullOrWhiteSpace(j.GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task Lista_BuscaPorResidenteSinTildesNiMayusculas_YPagina()
    {
        var admin = await Admin();
        Residente("Ana", "Álvarez"); Residente("Beto", "Zeta"); Residente("Carla", "Zuñiga");
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        var a = await Json(await admin.GetAsync("/api/fees?period=2027-03-01&buscar=alvarez"));
        Assert.Equal(1, a.GetProperty("total").GetInt32());
        Assert.Equal("Álvarez, Ana", a.GetProperty("items")[0].GetProperty("residentName").GetString());
        Assert.Equal(1, (await Json(await admin.GetAsync("/api/fees?period=2027-03-01&buscar=ZUNIGA"))).GetProperty("total").GetInt32());
        Assert.Equal(0, (await Json(await admin.GetAsync("/api/fees?period=2027-03-01&buscar=%25"))).GetProperty("total").GetInt32());
        var pag = await Json(await admin.GetAsync("/api/fees?period=2027-03-01&tamano=2&pagina=2"));
        Assert.Equal(3, pag.GetProperty("total").GetInt32());
        Assert.Equal(1, pag.GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/fees?period=2027-03-01&pagina=0")).StatusCode);
    }

    [Fact]
    public async Task Lista_ConPermisoVerAlcanza_SinPermisoDa403_SinSesionDa401()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "lector_cuotas", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "cuotas", true, false);
        var ver = await _f.ClienteConSesion("lector_cuotas", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await ver.GetAsync("/api/fees?period=2027-03-01")).StatusCode);
        await _f.Permisos(admin, id, "cuotas", false, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.GetAsync("/api/fees?period=2027-03-01")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/fees?period=2027-03-01")).StatusCode);
    }
}
