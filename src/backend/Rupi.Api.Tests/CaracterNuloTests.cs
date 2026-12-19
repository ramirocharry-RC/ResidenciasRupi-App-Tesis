using System.Net;
using System.Net.Http.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>PostgreSQL no guarda el carácter nulo (U+0000) en un texto: si llega a la base, el servidor responde 500. El fuzzing con sesión del CI lo encontró en
/// GET /api/empleados?buscar=%00. Ninguna entrada (consulta o cuerpo) con ese carácter puede dar 500: se rechaza con 400 antes de llegar a la base.</summary>
public class CaracterNuloTests : IDisposable
{
    private readonly RupiFactory _f = Preparar();

    private static RupiFactory Preparar() { RupiFactory.ReiniciarBase(); return new RupiFactory(); }
    public void Dispose() => _f.Dispose();
    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    [Theory]
    [InlineData("/api/empleados?buscar=%00")]
    [InlineData("/api/empleados?buscar=a%00b")]
    [InlineData("/api/residents?buscar=%00")]
    [InlineData("/api/business-units?buscar=%00")]
    [InlineData("/api/fees?period=2027-03&buscar=%00")]
    [InlineData("/api/reports/debt?date=%00")]
    [InlineData("/api/cash-movements?from=%00&to=%00")]
    public async Task Consulta_ConCaracterNulo_Rechaza400YNuncaDa500(string ruta)
    {
        var r = await (await Admin()).GetAsync(ruta);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Consulta_ConTextoNormal_SigueFuncionando()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/empleados?buscar=ana")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/residents?buscar=P%C3%A9rez")).StatusCode);
    }

    [Fact]
    public async Task Cuerpo_ConCaracterNuloEnUnTexto_NoDa500()
    {
        var admin = await Admin();
        var unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia nulo','residencia',true) RETURNING id");
        var nulo = "x\u0000y";
        var casos = new (string Ruta, object Cuerpo)[]
        {
            ("/api/empleados", new { firstName = nulo, lastName = "Demo", documentNumber = "30111222" }),
            ("/api/residents", new { firstName = nulo, lastName = "Demo", monthlyFeeAmount = 100 }),
            ("/api/business-units", new { name = nulo, unitType = "residencia" }),
            ("/api/tax-services", new { businessUnitId = unidad, name = nulo, serviceType = "servicio" }),
            ("/api/cash-operation-groups", new { name = nulo, isHeader = false, isIncome = true }),
            ("/api/usuarios", new { userName = nulo, password = "ClaveDePrueba-2026" }),
        };
        foreach (var (ruta, cuerpo) in casos)
        {
            var r = await admin.PostAsJsonAsync(ruta, cuerpo);
            Assert.True((int)r.StatusCode is >= 400 and < 500, $"{ruta} respondió {(int)r.StatusCode}");
        }
    }
}
