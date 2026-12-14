using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU11 (baja de residente): un test por criterio. Datos inventados.</summary>
public class BajaResidenteTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _hab;
    private int _camas;

    public BajaResidenteTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo baja','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({_unidad},'H1','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private (int Residente, int Cama) ResidenteConCama()
    {
        var r = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Baja','Demo',1000,true) RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C{++_camas}',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({r},{cama},'2026-01-01') RETURNING id");
        return (r, cama);
    }

    private static void Cuota(int residente, string periodo, decimal importe, string estado) =>
        RupiFactory.Escalar<int>($"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({residente},'{periodo}','{periodo[..8]}10','Alquiler','cuota',{importe.ToString(System.Globalization.CultureInfo.InvariantCulture)},'{estado}') RETURNING id");

    // CA1
    [Fact]
    public async Task HU11_DaBaja_ResidenteActivo_PasaInactivoLiberaCamaYConservaHistorial()
    {
        var admin = await Admin();
        var (r, cama) = ResidenteConCama();
        Cuota(r, "2027-01-01", 1000m, "pagada");
        var res = await admin.PostAsync($"/api/residents/{r}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.False(RupiFactory.Escalar<bool>($"SELECT is_active FROM residents WHERE id={r}"));
        // La cama queda libre (sin asignación vigente) y la asignación vieja se conserva, cerrada.
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={cama} AND end_date IS NULL"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE resident_id={r} AND end_date IS NOT NULL"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={r}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM residents WHERE id={r}"));
        // La cama se puede asignar a otra persona.
        var otro = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Otra','Persona',500,true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({otro},{cama},'2026-12-20') RETURNING id");
    }

    // CA2
    [Fact]
    public async Task HU11_DaBaja_ResidenteConDeuda_AvisaSaldoAntesDeConfirmar()
    {
        var admin = await Admin();
        var (r, cama) = ResidenteConCama();
        Cuota(r, "2027-01-01", 300m, "pendiente");
        Cuota(r, "2027-02-01", 200.50m, "pendiente");
        Cuota(r, "2027-03-01", 999m, "pagada");

        var aviso = await admin.PostAsync($"/api/residents/{r}/deactivate", null);
        Assert.Equal(HttpStatusCode.Conflict, aviso.StatusCode);
        var j = await aviso.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(j.GetProperty("requiereConfirmacion").GetBoolean());
        Assert.Equal(500.50m, j.GetProperty("saldo").GetDecimal());
        Assert.Contains("500,50", j.GetProperty("mensaje").GetString()!);
        Assert.True(RupiFactory.Escalar<bool>($"SELECT is_active FROM residents WHERE id={r}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={cama} AND end_date IS NULL"));

        var ok = await admin.PostAsJsonAsync($"/api/residents/{r}/deactivate", new { confirmarDeuda = true });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(RupiFactory.Escalar<bool>($"SELECT is_active FROM residents WHERE id={r}"));
        // La baja no borra ni perdona la deuda.
        Assert.Equal(3, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={r}"));
        Assert.Equal(2, RupiFactory.Escalar<int>($"SELECT count(*) FROM monthly_fees WHERE resident_id={r} AND status='pendiente'"));
        Assert.Contains("500,50", (await ok.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()!);
    }

    // CA3
    [Fact]
    public async Task HU11_IntentaDarBajaOtra_ResidenteYaInactivo_Rechaza()
    {
        var admin = await Admin();
        var (r, _) = ResidenteConCama();
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/residents/{r}/deactivate", null)).StatusCode);
        var otra = await admin.PostAsync($"/api/residents/{r}/deactivate", null);
        Assert.Equal(HttpStatusCode.Conflict, otra.StatusCode);
        Assert.Contains("inactivo", (await otra.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()!);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='residents' AND record_id={r} AND action='inactivar'"));
    }

    // CA4
    [Fact]
    public async Task HU11_Completa_Accion_MuestraCartelYGuardaRegistroEnHistorial()
    {
        var admin = await Admin();
        var (r, _) = ResidenteConCama();
        var j = await (await admin.PostAsync($"/api/residents/{r}/deactivate", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Baja Demo", j.GetProperty("mensaje").GetString()!);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='residents' AND record_id={r} AND action='inactivar' AND business_unit_id={_unidad}"));
    }

    [Fact]
    public async Task HU11_DaBaja_AsignacionQueEmpiezaEnElFuturo_NoRompeLaRestriccionDeFechas()
    {
        var admin = await Admin();
        var r = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Futuro','Demo',1000,true) RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'CF',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({r},{cama},'2099-01-01') RETURNING id");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/residents/{r}/deactivate", null)).StatusCode);
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={cama} AND end_date IS NULL"));
    }

    // HU19 muestra "anterior → nuevo" solo si el detalle sigue la convención {"antes":{...},"despues":{...}} (como HU12 y HU16).
    [Fact]
    public async Task HU11_DetalleDelHistorial_SigueLaConvencionAntesDespues()
    {
        var admin = await Admin();
        var (r, cama) = ResidenteConCama();
        Cuota(r, "2027-01-01", 300m, "pendiente");
        await admin.PostAsJsonAsync($"/api/residents/{r}/deactivate", new { confirmarDeuda = true });
        var detalle = JsonDocument.Parse(RupiFactory.Escalar<string>($"SELECT detail FROM audit_log WHERE table_name='residents' AND record_id={r}")).RootElement;
        Assert.True(detalle.GetProperty("antes").GetProperty("is_active").GetBoolean());
        Assert.False(detalle.GetProperty("despues").GetProperty("is_active").GetBoolean());
        Assert.Equal(300m, detalle.GetProperty("saldo").GetDecimal());
        Assert.Equal(cama, detalle.GetProperty("cama").GetInt32());
    }

    // Decisión de Ramiro (14/12): un residente con reservas no se puede dar de baja. Se cuentan las vigentes (del año en curso en adelante).
    [Fact]
    public async Task HU11_DaBaja_ResidenteConReservaVigente_SeRechazaYNoCambiaNada()
    {
        var admin = await Admin();
        var (r, cama) = ResidenteConCama();
        var otraCama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'CR',true) RETURNING id");
        var anio = DateTime.UtcNow.AddHours(-3).Year + 1;
        RupiFactory.Escalar<int>($"INSERT INTO bed_reservations(resident_id,bed_id,reservation_year,reservation_date) VALUES ({r},{otraCama},{anio},'2026-12-01') RETURNING id");
        foreach (var cuerpo in new object?[] { null, new { confirmarDeuda = true } })
        {
            var res = cuerpo is null ? await admin.PostAsync($"/api/residents/{r}/deactivate", null) : await admin.PostAsJsonAsync($"/api/residents/{r}/deactivate", cuerpo);
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            var mensaje = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()!;
            Assert.Contains("reserva", mensaje);
            Assert.Contains(anio.ToString(), mensaje);
            Assert.Contains("CR", mensaje);
            Assert.False(((await res.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("requiereConfirmacion", out _)));
        }
        Assert.True(RupiFactory.Escalar<bool>($"SELECT is_active FROM residents WHERE id={r}"));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM bed_assignments WHERE bed_id={cama} AND end_date IS NULL"));
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='residents' AND record_id={r}"));
    }

    [Fact]
    public async Task HU11_DaBaja_ConReservaDeUnAnioPasado_SiSePermite()
    {
        var admin = await Admin();
        var (r, _) = ResidenteConCama();
        var otraCama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'CP',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_reservations(resident_id,bed_id,reservation_year,reservation_date) VALUES ({r},{otraCama},2020,'2019-12-01') RETURNING id");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/residents/{r}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task HU11_DosBajasAlMismoTiempo_UnaSolaSeAplica()
    {
        var admin = await Admin();
        var (r, _) = ResidenteConCama();
        var rs = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => admin.PostAsync($"/api/residents/{r}/deactivate", null)));
        Assert.Equal(1, rs.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(3, rs.Count(x => x.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='residents' AND record_id={r}"));
    }

    [Fact]
    public async Task HU11_ResidenteInexistente_Devuelve404_ConSoloVer403_SinSesion401()
    {
        var admin = await Admin();
        var (r, _) = ResidenteConCama();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/residents/999999/deactivate", null)).StatusCode);
        var id = await _f.CrearUsuario(admin, "solo_ver_res", "ClaveDePrueba-2026");
        await _f.Permisos(admin, id, "residentes", true, false);
        var ver = await _f.ClienteConSesion("solo_ver_res", "ClaveDePrueba-2026");
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsync($"/api/residents/{r}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PostAsync($"/api/residents/{r}/deactivate", null)).StatusCode);
        Assert.True(RupiFactory.Escalar<bool>($"SELECT is_active FROM residents WHERE id={r}"));
    }
}
