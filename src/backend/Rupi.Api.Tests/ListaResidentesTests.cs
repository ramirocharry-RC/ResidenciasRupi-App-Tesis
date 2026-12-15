using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU06c (buscar residentes): un test por criterio. Datos inventados.</summary>
public class ListaResidentesTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _hab;
    private int _camas;

    public ListaResidentesTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo lista','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({_unidad},'H7','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private int Residente(string nombre, string apellido, string? documento = null, bool activo = true, bool conCama = true)
    {
        var doc = documento is null ? "NULL" : $"'{documento}'";
        var r = RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,document_number,monthly_fee_amount,is_active) VALUES ('{nombre}','{apellido}',{doc},1000,{(activo ? "true" : "false")}) RETURNING id");
        if (!conCama) return r;
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',true) RETURNING id");
        var fin = activo ? "NULL" : "'2026-06-30'";
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({r},{cama},'2026-01-01',{fin}) RETURNING id");
        return r;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static List<string> Apellidos(JsonElement j) => j.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("lastName").GetString()!).ToList();

    // Hallazgo B2 del Probador: un texto con letras no se toma como documento por los dígitos que tenga.
    [Theory]
    [InlineData("UiSin2")]
    [InlineData("Ana2")]
    [InlineData("a1")]
    [InlineData("DOC 30111222 x")]
    public async Task Busca_TextoConLetrasYDigitos_NoTraeResidentesPorLosDigitos(string texto)
    {
        var admin = await Admin();
        Residente("Beto", "Prueba", "30111222");
        Residente("Carla", "Otra", "40222333");
        var j = await Json(await admin.GetAsync($"/api/residents?buscar={Uri.EscapeDataString(texto)}"));
        Assert.Equal(0, j.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("30111222")]
    [InlineData("30.111.222")]
    [InlineData("30-111")]
    [InlineData("111 222")]
    public async Task Busca_TextoSoloNumerico_SigueEncontrandoPorDocumentoConOSinPuntos(string texto)
    {
        var admin = await Admin();
        Residente("Beto", "Prueba", "30.111.222");
        Residente("Carla", "Otra", "40222333");
        var j = await Json(await admin.GetAsync($"/api/residents?buscar={Uri.EscapeDataString(texto)}"));
        Assert.Equal(new List<string> { "Prueba" }, Apellidos(j));
    }

    // CA1 [normal]: Dado un texto, cuando se busca, entonces se filtran los residentes.
    [Fact]
    public async Task HU06c_Busca_Texto_FiltranResidentes()
    {
        var admin = await Admin();
        Residente("Ana", "Demo", "30111222");
        Residente("Beto", "Prueba", "28999000");
        Residente("Carla", "Demostrada");

        var porApellido = await Json(await admin.GetAsync("/api/residents?buscar=Dem"));
        Assert.Equal(["Demo", "Demostrada"], Apellidos(porApellido));
        Assert.Equal(2, porApellido.GetProperty("total").GetInt32());

        Assert.Equal(["Prueba"], Apellidos(await Json(await admin.GetAsync("/api/residents?buscar=beto"))));            // sin distinguir mayúsculas
        Assert.Equal(["Prueba"], Apellidos(await Json(await admin.GetAsync("/api/residents?buscar=Prueba%20Beto"))));    // "apellido nombre"
        Assert.Equal(["Demo"], Apellidos(await Json(await admin.GetAsync("/api/residents?buscar=30.111.222"))));         // DNI con puntos
        Assert.Equal(["Demo"], Apellidos(await Json(await admin.GetAsync("/api/residents?buscar=30111222"))));
        // Sin texto: todos, ordenados por apellido, nombre e id.
        Assert.Equal(["Demo", "Demostrada", "Prueba"], Apellidos(await Json(await admin.GetAsync("/api/residents"))));
    }

    // Lo que la lista muestra de cada residente: estado y cama actual (residencia, habitación, cama).
    [Fact]
    public async Task HU06c_Lista_MuestraEstadoYCamaActual()
    {
        var admin = await Admin();
        Residente("Ana", "Activa");
        Residente("Beto", "Baja", activo: false);
        Residente("Carla", "Sincama", conCama: false);

        var items = (await Json(await admin.GetAsync("/api/residents"))).GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("lastName").GetString()!);
        var activa = items["Activa"];
        Assert.True(activa.GetProperty("isActive").GetBoolean());
        Assert.Equal("Residencia demo lista", activa.GetProperty("unitName").GetString());
        Assert.Equal("H7", activa.GetProperty("roomNumber").GetString());
        Assert.Equal("C1", activa.GetProperty("bedNumber").GetString());
        Assert.False(items["Baja"].GetProperty("isActive").GetBoolean());
        Assert.Equal(JsonValueKind.Null, items["Baja"].GetProperty("bedNumber").ValueKind);   // la asignación cerrada no es la cama actual
        Assert.Equal(JsonValueKind.Null, items["Sincama"].GetProperty("unitName").ValueKind);
    }

    // CA3 [borde]: Dada una búsqueda sin resultados, cuando se ejecuta, entonces se informa.
    [Fact]
    public async Task HU06c_Ejecuta_BusquedaSinResultados_DevuelveListaVaciaConTotalCero()
    {
        var admin = await Admin();
        Residente("Ana", "Demo");
        var r = await admin.GetAsync("/api/residents?buscar=zzzz");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Empty(j.GetProperty("items").EnumerateArray());
        Assert.Equal(0, j.GetProperty("total").GetInt32());
    }

    // CA4 [error]: Dado un usuario sin permiso 'ver' en Residentes, cuando busca, entonces se rechaza.
    [Fact]
    public async Task HU06c_Busca_UsuarioSinPermisoVer_Rechaza()
    {
        var admin = await Admin();
        var id = await _f.CrearUsuario(admin, "sin_res_lista", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "caja", true, false); // permiso de otro módulo
        var c = await _f.ClienteConSesion("sin_res_lista", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/residents")).StatusCode);

        var ver = await _f.CrearUsuario(admin, "solo_ver_res", "ClaveDePrueba-2026");
        await _f.Permisos(admin, ver, "residentes", true, false);
        var cv = await _f.ClienteConSesion("solo_ver_res", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await cv.GetAsync("/api/residents?buscar=a")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/residents")).StatusCode);
    }

    [Fact]
    public async Task HU06c_Lista_PaginaYTamanoInvalidos_Dan400YElTamanoSeAcota()
    {
        var admin = await Admin();
        for (var i = 0; i < 3; i++) Residente($"N{i}", $"Ape{i}", conCama: false);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/residents?pagina=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/residents?pagina=abc")).StatusCode);
        var j = await Json(await admin.GetAsync("/api/residents?tamano=2&pagina=2"));
        Assert.Equal(["Ape2"], Apellidos(j));
        Assert.Equal(3, j.GetProperty("total").GetInt32());
        Assert.Equal(100, (await Json(await admin.GetAsync("/api/residents?tamano=9999"))).GetProperty("tamano").GetInt32());
    }
}
