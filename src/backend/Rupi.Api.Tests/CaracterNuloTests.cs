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
    [InlineData("/api/reports/monthly?period=2026-03&type=%00")]
    [InlineData("/api/reports/monthly?period=%00")]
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

    // Cualquier texto del cuerpo JSON con U+0000 se rechaza en la entrada (400 con el formato de error de siempre), también en los campos que no tienen una regla propia.
    private static async Task Rechazado(HttpResponseMessage r, string donde, string campo)
    {
        Assert.True(r.StatusCode == HttpStatusCode.BadRequest, $"{donde} respondió {(int)r.StatusCode}");
        var j = await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal("El pedido tiene caracteres no permitidos", j.GetProperty("mensaje").GetString());
        Assert.Equal(campo, j.GetProperty("errores")[0].GetProperty("campo").GetString());
    }

    [Fact]
    public async Task Cuerpo_ResidenteConNombreAnaNulo_Rechaza400()
    {
        var admin = await Admin();
        await Rechazado(await admin.PostAsJsonAsync("/api/residents", new { firstName = "Ana\u0000", lastName = "Demo", monthlyFeeAmount = 100 }), "POST /api/residents", "firstName");
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM residents"));
    }

    [Fact]
    public async Task Cuerpo_EmpleadoConNombreODniNulo_Rechaza400()
    {
        var admin = await Admin();
        var alta = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Beto", lastName = "Demo", documentNumber = "30111222" });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var id = (await alta.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetInt32();
        await Rechazado(await admin.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = "Beto\u0000", lastName = "Demo", documentNumber = "30111222" }), "PUT empleados nombre", "firstName");
        await Rechazado(await admin.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = "Beto", lastName = "Demo", documentNumber = "3011\u00001222" }), "PUT empleados DNI", "documentNumber");
        await Rechazado(await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Cora", lastName = "Demo", documentNumber = "30\u0000999" }), "POST empleados DNI", "documentNumber");
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM employees"));
    }

    [Fact]
    public async Task Cuerpo_ConceptoDeCajaConNulo_Rechaza400()
    {
        var admin = await Admin();
        var unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia nulo caja','residencia',true) RETURNING id");
        var moneda = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') ON CONFLICT (code) DO UPDATE SET name=EXCLUDED.name RETURNING id");
        var g = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Egresos nulo',false,true,false) RETURNING id");
        var op = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({g},'Pago nulo',true,true) RETURNING id");
        object Mov(string concepto, string planilla = "P-1", string pagarA = "Empresa") => new { businessUnitId = unidad, cashOperationId = op, currencyId = moneda, movementDate = "2026-12-10", amount = 10, receiptNumber = planilla, paidTo = pagarA, observations = concepto };
        await Rechazado(await admin.PostAsJsonAsync("/api/cash-movements", Mov("Pago\u0000luz")), "POST caja concepto", "observations");
        await Rechazado(await admin.PostAsJsonAsync("/api/cash-movements", Mov("Pago luz", planilla: "P\u00001")), "POST caja planilla", "receiptNumber");
        await Rechazado(await admin.PostAsJsonAsync("/api/cash-movements", Mov("Pago luz", pagarA: "Em\u0000presa")), "POST caja pagar a", "paidTo");
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM cash_movements"));
    }
}
