using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU06d (modificar la ficha y cambiar de cama): GET, PUT y POST change-bed de /api/residents/{id}. Datos inventados.</summary>
public class ModificarResidenteTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _hab;
    private int _camas;

    public ModificarResidenteTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo cambio','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({_unidad},'H2','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private int Cama(bool activa = true) =>
        RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',{(activa ? "true" : "false")}) RETURNING id");
    private int Residente(int? cama, bool activo = true, string nombre = "Ana", string apellido = "Demo", string inicio = "2026-01-01")
    {
        var r = RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,document_number,phone,email,monthly_fee_amount,is_active) VALUES ('{nombre}','{apellido}','30111222','351-555-0101','ana@ejemplo.com',1000,{(activo ? "true" : "false")}) RETURNING id");
        if (cama is not null)
            RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({r},{cama},'{inicio}',{(activo ? "NULL" : "'2026-06-30'")}) RETURNING id");
        return r;
    }
    private static object Ficha(string nombre = "Ana", string apellido = "Demo", string? doc = "30111222", string? tel = "351-555-0101",
        string? email = "ana@ejemplo.com", decimal cuota = 1000m) =>
        new { firstName = nombre, lastName = apellido, documentNumber = doc, phone = tel, email, monthlyFeeAmount = cuota };
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static int AsignacionesVigentes(int residente) =>
        RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE resident_id={residente} AND end_date IS NULL");

    [Fact]
    public async Task HU06d_ConsultaLaFicha_ConSuCamaActual()
    {
        var admin = await Admin();
        var cama = Cama();
        var id = Residente(cama);
        var j = await Json(await admin.GetAsync($"/api/residents/{id}"));
        Assert.Equal("Ana", j.GetProperty("firstName").GetString());
        Assert.Equal(1000m, j.GetProperty("monthlyFeeAmount").GetDecimal());
        var bed = j.GetProperty("bed");
        Assert.Equal(cama, bed.GetProperty("bedId").GetInt32());
        Assert.Equal("H2", bed.GetProperty("roomNumber").GetString());
        Assert.Equal("Residencia demo cambio", bed.GetProperty("unitName").GetString());
        Assert.Equal(_unidad, bed.GetProperty("unitId").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/residents/999999")).StatusCode);
        var sinCama = Residente(null, nombre: "Beto", apellido: "Sin");
        Assert.Equal(JsonValueKind.Null, (await Json(await admin.GetAsync($"/api/residents/{sinCama}"))).GetProperty("bed").ValueKind);
    }

    // CA1 [normal]: la ficha modificada queda guardada.
    [Fact]
    public async Task HU06d_ModificaSuFicha_ResidenteActivo_CambiosQuedanGuardados()
    {
        var admin = await Admin();
        var id = Residente(Cama());
        var r = await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(nombre: "  Ana María ", apellido: "Pérez", doc: "", tel: "", email: null, cuota: 1500.50m));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Se modificó la ficha de Ana María Pérez", (await Json(r)).GetProperty("mensaje").GetString());
        var j = await Json(await admin.GetAsync($"/api/residents/{id}"));
        Assert.Equal("Ana María", j.GetProperty("firstName").GetString());
        Assert.Equal("Pérez", j.GetProperty("lastName").GetString());
        Assert.Equal(JsonValueKind.Null, j.GetProperty("documentNumber").ValueKind);
        Assert.Equal(JsonValueKind.Null, j.GetProperty("phone").ValueKind);
        Assert.Equal(1500.50m, j.GetProperty("monthlyFeeAmount").GetDecimal());
        Assert.True(j.GetProperty("isActive").GetBoolean());
    }

    [Theory]
    [InlineData("", "Demo", "firstName")]
    [InlineData("Ana", "  ", "lastName")]
    public async Task HU06d_ModificaSuFicha_ObligatorioVacio_Rechaza400SenialandoElCampo(string nombre, string apellido, string campo)
    {
        var admin = await Admin();
        var id = Residente(Cama());
        var r = await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(nombre, apellido));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(campo, (await Json(r)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()));
        Assert.Equal("Ana", (await Json(await admin.GetAsync($"/api/residents/{id}"))).GetProperty("firstName").GetString());
    }

    [Theory]
    [InlineData("cuota", "0")]
    [InlineData("cuota", "-1")]
    [InlineData("cuota", "10000000000")]
    [InlineData("cuota", "10.555")]
    [InlineData("email", "sin-arroba")]
    [InlineData("phone", "123")]
    [InlineData("doc", "a b$")]
    public async Task HU06d_ModificaSuFicha_DatoInvalido_Rechaza400(string campo, string valor)
    {
        var admin = await Admin();
        var id = Residente(Cama());
        var ficha = campo switch
        {
            "cuota" => Ficha(cuota: decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture)),
            "email" => Ficha(email: valor),
            "phone" => Ficha(tel: valor),
            _ => Ficha(doc: valor),
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/residents/{id}", ficha)).StatusCode);
    }

    [Fact]
    public async Task HU06d_ModificaSuFicha_ResidenteInactivoOInexistente_Rechaza()
    {
        var admin = await Admin();
        var baja = Residente(Cama(), activo: false);
        var r = await admin.PutAsJsonAsync($"/api/residents/{baja}", Ficha());
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("baja", (await Json(r)).GetProperty("mensaje").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/residents/999999", Ficha())).StatusCode);
    }

    // CA2 [normal]: el cambio cierra la asignación vigente (end_date) y abre otra; la cama anterior queda libre.
    [Fact]
    public async Task HU06d_Confirma_CambioCama_CamaAnteriorLiberaNueva()
    {
        var admin = await Admin();
        var vieja = Cama(); var nueva = Cama();
        var id = Residente(vieja, inicio: "2026-01-01");
        var r = await admin.PostAsJsonAsync($"/api/residents/{id}/change-bed", new { bedId = nueva, startDate = "2026-12-10" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Se cambió a Ana Demo de la cama C1 de la habitación H2 a la cama C2 de la habitación H2", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(1, AsignacionesVigentes(id));
        Assert.Equal(nueva, RupiFactory.Escalar<int>($"SELECT bed_id FROM bed_assignments WHERE resident_id={id} AND end_date IS NULL"));
        Assert.Equal("2026-12-10", RupiFactory.Escalar<string>($"SELECT to_char(end_date,'YYYY-MM-DD') FROM bed_assignments WHERE resident_id={id} AND bed_id={vieja}"));
        Assert.Equal("2026-12-10", RupiFactory.Escalar<string>($"SELECT to_char(start_date,'YYYY-MM-DD') FROM bed_assignments WHERE resident_id={id} AND bed_id={nueva}"));
        Assert.Equal(2, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE resident_id={id}")); // el historial se conserva
        // La anterior queda libre: otro residente puede tomarla.
        var otro = Residente(null, nombre: "Beto", apellido: "Otro");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/residents/{otro}/change-bed", new { bedId = vieja, startDate = "2026-12-11" })).StatusCode);
    }

    // CA3 y CA5: cama nueva ocupada → se rechaza con "Esa cama está ocupada" y no se crea ninguna asignación.
    [Fact]
    public async Task HU06d_IntentaCambio_CamaNuevaOcupada_RechazaYNoCreaAsignacion()
    {
        var admin = await Admin();
        var mia = Cama(); var ocupada = Cama();
        var id = Residente(mia);
        Residente(ocupada, nombre: "Beto", apellido: "Ocupa");
        var r = await admin.PostAsJsonAsync($"/api/residents/{id}/change-bed", new { bedId = ocupada, startDate = "2026-12-10" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("Esa cama está ocupada", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE resident_id={id}"));
        Assert.Equal(mia, RupiFactory.Escalar<int>($"SELECT bed_id FROM bed_assignments WHERE resident_id={id} AND end_date IS NULL"));
    }

    [Fact]
    public async Task HU06d_IntentaCambio_CasosNoPermitidos_Rechaza()
    {
        var admin = await Admin();
        var mia = Cama(); var libre = Cama(); var apagada = Cama(activa: false);
        var id = Residente(mia, inicio: "2026-06-01");
        string Url(int r) => $"/api/residents/{r}/change-bed";

        var igual = await admin.PostAsJsonAsync(Url(id), new { bedId = mia, startDate = "2026-12-10" });
        Assert.Equal(HttpStatusCode.Conflict, igual.StatusCode);
        Assert.Contains("ya está en esa cama", (await Json(igual)).GetProperty("mensaje").GetString());

        var antes = await admin.PostAsJsonAsync(Url(id), new { bedId = libre, startDate = "2026-05-31" });
        Assert.Equal(HttpStatusCode.BadRequest, antes.StatusCode);
        Assert.Contains("startDate", (await Json(antes)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()));

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Url(id), new { bedId = apagada, startDate = "2026-12-10" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync(Url(id), new { bedId = 999999, startDate = "2026-12-10" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync(Url(999999), new { bedId = libre, startDate = "2026-12-10" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Url(id), new { startDate = "2026-12-10" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Url(id), new { bedId = libre })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Url(id), new { bedId = libre, startDate = "2101-01-01" })).StatusCode);

        var baja = Residente(Cama(), activo: false, nombre: "Beto", apellido: "Baja");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Url(baja), new { bedId = libre, startDate = "2026-12-10" })).StatusCode);

        // Nada se movió.
        Assert.Equal(mia, RupiFactory.Escalar<int>($"SELECT bed_id FROM bed_assignments WHERE resident_id={id} AND end_date IS NULL"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE resident_id={id}"));
    }

    [Fact]
    public async Task HU06d_CambioCama_ResidenteSinCama_LeAsignaLaNueva()
    {
        var admin = await Admin();
        var libre = Cama();
        var id = Residente(null);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/residents/{id}/change-bed", new { bedId = libre, startDate = "2026-12-10" })).StatusCode);
        Assert.Equal(libre, RupiFactory.Escalar<int>($"SELECT bed_id FROM bed_assignments WHERE resident_id={id} AND end_date IS NULL"));
    }

    [Fact]
    public async Task HU06d_CambioCama_DosResidentesALaMismaCamaLibre_SoloUnoLaTiene()
    {
        var admin = await Admin();
        var libre = Cama();
        var a = Residente(Cama(), nombre: "A", apellido: "Uno");
        var b = Residente(Cama(), nombre: "B", apellido: "Dos");
        var tareas = new[] { a, b }.Select(id => admin.PostAsJsonAsync($"/api/residents/{id}/change-bed", new { bedId = libre, startDate = "2026-12-10" })).ToArray();
        var estados = (await Task.WhenAll(tareas)).Select(r => r.StatusCode).OrderBy(s => (int)s).ToList();
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], estados);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={libre} AND end_date IS NULL"));
        Assert.Equal(1, AsignacionesVigentes(a) + AsignacionesVigentes(b) - 1);
    }

    [Fact]
    public async Task HU06d_ModificaOCambiaCama_UsuarioSinPermisoModificar_Rechaza()
    {
        var admin = await Admin();
        var id = Residente(Cama()); var libre = Cama();
        var ver = await _f.CrearUsuario(admin, "solo_ver_mod", "ClaveDePrueba-2026");
        await _f.Permisos(admin, ver, "residentes", true, false);
        var cv = await _f.ClienteConSesion("solo_ver_mod", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.OK, (await cv.GetAsync($"/api/residents/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cv.PutAsJsonAsync($"/api/residents/{id}", Ficha(nombre: "Hack"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cv.PostAsJsonAsync($"/api/residents/{id}/change-bed", new { bedId = libre, startDate = "2026-12-10" })).StatusCode);
        var anon = _f.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsJsonAsync($"/api/residents/{id}", Ficha())).StatusCode);
        Assert.Equal("Ana", RupiFactory.Escalar<string>($"SELECT first_name FROM residents WHERE id={id}"));
    }

    // CA4 [normal, agregado]: cartel (mensaje) y fila en audit_log con usuario, fecha y detalle antes/después.
    [Fact]
    public async Task HU06d_Completa_Accion_EscribeAuditLogConAntesYDespues()
    {
        var admin = await Admin();
        var vieja = Cama(); var nueva = Cama();
        var id = Residente(vieja);
        await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(apellido: "Nuevo"));
        await admin.PostAsJsonAsync($"/api/residents/{id}/change-bed", new { bedId = nueva, startDate = "2026-12-10" });
        foreach (var accion in new[] { "modificar", "cambiar_cama" })
        {
            Assert.Equal(1, RupiFactory.Escalar<int>(
                $"SELECT count(*) FROM audit_log WHERE table_name='residents' AND record_id={id} AND action='{accion}' AND user_id IS NOT NULL AND action_at IS NOT NULL AND detail IS NOT NULL"));
            using var doc = JsonDocument.Parse(RupiFactory.Escalar<string>($"SELECT detail FROM audit_log WHERE table_name='residents' AND record_id={id} AND action='{accion}'"));
            Assert.Equal(JsonValueKind.Object, doc.RootElement.GetProperty("antes").ValueKind);
            Assert.Equal(JsonValueKind.Object, doc.RootElement.GetProperty("despues").ValueKind);
        }
    }

    [Fact]
    public async Task HU06d_ModificaSuFicha_SinCambios_NoEscribeAuditLog()
    {
        var admin = await Admin();
        var id = Residente(Cama());
        var r = await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("sin cambios", (await Json(r)).GetProperty("mensaje").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='residents'"));
    }
}
