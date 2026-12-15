using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Criterio común de todos los buscadores (residentes, empleados, residencias): ignoran mayúsculas y tildes (pena = Peña,
/// nunez = Núñez), toman % y _ como texto, y una página fuera de rango se limita a la última. Datos inventados.
/// </summary>
public class BuscadoresTests : IDisposable
{
    private readonly RupiFactory _f;

    public BuscadoresTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpClient c, string url) => await c.GetFromJsonAsync<JsonElement>(url);
    private static void Residente(string nombre, string apellido, string? doc = null) =>
        RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,document_number,monthly_fee_amount,is_active) VALUES ('{nombre}','{apellido}',{(doc is null ? "NULL" : $"'{doc}'")},1000,true) RETURNING id");
    private static void Empleado(string nombre, string apellido) =>
        RupiFactory.Escalar<int>($"INSERT INTO employees(first_name,last_name,is_active) VALUES ('{nombre}','{apellido}',true) RETURNING id");
    private static void Residencia(string nombre) =>
        RupiFactory.Escalar<int>($"INSERT INTO business_units(name,unit_type,is_active) VALUES ('{nombre}','residencia',true) RETURNING id");

    [Theory]
    [InlineData("/api/residents")]
    [InlineData("/api/empleados")]
    [InlineData("/api/business-units")]
    public async Task Busca_SinTildesNiEnie_EncuentraConTildeYEnie(string ruta)
    {
        var admin = await Admin();
        Residente("Ana", "Peña"); Residente("Beto", "Núñez");
        Empleado("Ana", "Peña"); Empleado("Beto", "Núñez");
        Residencia("Peña Norte"); Residencia("Núñez Sur");

        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=pena")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=NUNEZ")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=n%C3%BA%C3%B1ez")).GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("/api/residents")]
    [InlineData("/api/empleados")]
    [InlineData("/api/business-units")]
    public async Task Busca_ConAcentoEnLoEscrito_EncuentraSinAcentoEnLoGuardado(string ruta)
    {
        var admin = await Admin();
        Residente("Ana", "Pena"); Empleado("Ana", "Pena"); Residencia("Pena Norte");
        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=Pe%C3%B1a")).GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("/api/residents")]
    [InlineData("/api/empleados")]
    [InlineData("/api/business-units")]
    public async Task Busca_PorcentajeYGuionBajo_SeTomanComoTexto(string ruta)
    {
        var admin = await Admin();
        Residente("Ana", "Cien%Por"); Residente("Beto", "Sin_Guion"); Residente("Carla", "Normal");
        Empleado("Ana", "Cien%Por"); Empleado("Beto", "Sin_Guion"); Empleado("Carla", "Normal");
        Residencia("Cien%Por"); Residencia("Sin_Guion"); Residencia("Normal");

        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=%25")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=_")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=n_g")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Json(admin, $"{ruta}?buscar=n%25p")).GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("/api/residents")]
    [InlineData("/api/empleados")]
    [InlineData("/api/business-units")]
    public async Task Lista_PaginaFueraDeRango_SeLimitaALaUltimaPagina(string ruta)
    {
        var admin = await Admin();
        for (var i = 0; i < 3; i++) { Residente("Ana", $"Apellido{i}"); Empleado("Ana", $"Apellido{i}"); Residencia($"Sede {i}"); }
        var j = await Json(admin, $"{ruta}?tamano=2&pagina=999");
        Assert.Equal(2, j.GetProperty("pagina").GetInt32());
        Assert.True(j.GetProperty("items").GetArrayLength() >= 1);
        var vacia = await Json(admin, $"{ruta}?buscar=zzzz&pagina=5");
        Assert.Equal(1, vacia.GetProperty("pagina").GetInt32());
        Assert.Equal(0, vacia.GetProperty("total").GetInt32());
    }
}
