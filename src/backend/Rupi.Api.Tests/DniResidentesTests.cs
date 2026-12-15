using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>DNI único de residentes (decisión de Ramiro 15/12, igual que empleados): alta y edición bloquean un documento repetido (409);
/// los nombres repetidos se permiten. Datos inventados.</summary>
public class DniResidentesTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _hab;
    private int _camas;

    public DniResidentesTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        var u = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo dni','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({u},'H2','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private int Cama() => RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',true) RETURNING id");
    private int Existente(string? doc, bool activo = true, string nombre = "Ana", string apellido = "Previa") =>
        RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,document_number,monthly_fee_amount,is_active) VALUES ('{nombre}','{apellido}',{(doc is null ? "NULL" : $"'{doc}'")},1000,{(activo ? "true" : "false")}) RETURNING id");
    private object Alta(string? doc, string nombre = "Beto", string apellido = "Nuevo") =>
        new { firstName = nombre, lastName = apellido, documentNumber = doc, monthlyFeeAmount = 1000m, bedId = Cama(), startDate = "2027-03-01" };
    private static int Residentes() => RupiFactory.Escalar<int>("SELECT count(*) FROM residents");
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    [Theory]
    [InlineData("30111222", "30111222")]
    [InlineData("30111222", "30.111.222")]
    [InlineData("30-111-222", "30 111 222")]
    [InlineData("DOC-AB-9", "doc ab 9")]
    public async Task Alta_DocumentoRepetido_409_SinCrearNada(string guardado, string nuevo)
    {
        var admin = await Admin();
        Existente(guardado);
        var asignaciones = RupiFactory.Escalar<int>("SELECT count(*) FROM bed_assignments");
        var r = await admin.PostAsJsonAsync("/api/residents", Alta(nuevo));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        var j = await Json(r);
        Assert.Contains("Ya existe un residente con ese DNI", j.GetProperty("mensaje").GetString());
        Assert.Equal("documentNumber", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(1, Residentes());
        Assert.Equal(asignaciones, RupiFactory.Escalar<int>("SELECT count(*) FROM bed_assignments"));
    }

    [Fact]
    public async Task Alta_DocumentoDeResidenteDadoDeBaja_TambienBloquea()
    {
        var admin = await Admin();
        Existente("30111222", activo: false);
        var r = await admin.PostAsJsonAsync("/api/residents", Alta("30111222"));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("dado de baja", (await Json(r)).GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task Alta_SinDocumento_NoEsRepetido_YNombresRepetidosSePermiten()
    {
        var admin = await Admin();
        Existente(null, nombre: "Beto", apellido: "Nuevo");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/residents", Alta(null))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/residents", Alta(""))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/residents", Alta("40555666"))).StatusCode);
    }

    [Fact]
    public async Task Alta_DosSimultaneasConElMismoDocumento_UnaCreaYLaOtraRecibe409()
    {
        var admin = await Admin();
        var a = Alta("30999888"); var b = Alta("30.999.888", nombre: "Carla");
        var rs = await Task.WhenAll(admin.PostAsJsonAsync("/api/residents", a), admin.PostAsJsonAsync("/api/residents", b));
        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, Residentes());
    }

    private static object Ficha(string? doc) => new { firstName = "Ana", lastName = "Previa", documentNumber = doc, phone = (string?)null, email = (string?)null, monthlyFeeAmount = 1000m };

    [Fact]
    public async Task Modificar_ConElDocumentoDeOtro_409_YConElPropioOK()
    {
        var admin = await Admin();
        Existente("30111222");
        var yo = Existente("40555666");
        var r = await admin.PutAsJsonAsync($"/api/residents/{yo}", Ficha("30.111.222"));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        var j = await Json(r);
        Assert.Contains("Ya existe un residente con ese DNI", j.GetProperty("mensaje").GetString());
        Assert.Equal("documentNumber", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal("40555666", RupiFactory.Escalar<string>($"SELECT document_number FROM residents WHERE id={yo}"));
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/residents/{yo}", Ficha("40555666"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/residents/{yo}", Ficha("40.555.666"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/residents/{yo}", Ficha("41000000"))).StatusCode);
    }
}
