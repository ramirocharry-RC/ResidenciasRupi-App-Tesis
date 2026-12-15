using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU02a (actualizar la cuota de un residente) por la ficha, PUT /api/residents/{id}: un test por criterio (cuota 300 a 320). Datos inventados.</summary>
public class CuotaDelResidenteTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _hab;

    public CuotaDelResidenteTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        var u = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo cuota','residencia',true) RETURNING id");
        _hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({u},'H1','cuadruple','femenino') RETURNING id");
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private int Residente()
    {
        var r = RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Demo',300,true) RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({_hab},'C1',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date) VALUES ({r},{cama},'2027-01-01') RETURNING id");
        return r;
    }

    private static object Ficha(decimal cuota) => new { firstName = "Ana", lastName = "Demo", documentNumber = (string?)null, phone = (string?)null, email = (string?)null, monthlyFeeAmount = cuota };
    private static decimal Importe(int residente, string periodo) => RupiFactory.Escalar<decimal>($"SELECT amount FROM monthly_fees WHERE resident_id={residente} AND period='{periodo}'");

    // CA1 [normal] T-HU02a-1: el nuevo valor rige para las cuotas futuras.
    [Fact]
    public async Task HU02a_CambiaValorSuCuota_Residente_RigeCuotasFuturas()
    {
        var admin = await Admin();
        var id = Residente();
        var r = await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(320m));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-04-01" });
        Assert.Equal(320m, Importe(id, "2027-04-01"));
    }

    // CA2 [borde] T-HU02a-2: una cuota ya generada (cobrada o pendiente) conserva su valor.
    [Fact]
    public async Task HU02a_CambiaValor_CuotaYaCobrada_NoModifica()
    {
        var admin = await Admin();
        var id = Residente();
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-03-01" });
        RupiFactory.Escalar<int>($"UPDATE monthly_fees SET status='pagada' WHERE resident_id={id} AND period='2027-03-01' RETURNING id");
        await admin.PostAsJsonAsync("/api/fees/generate", new { period = "2027-05-01" });
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(320m))).StatusCode);
        Assert.Equal(300m, Importe(id, "2027-03-01"));
        Assert.Equal("pagada", RupiFactory.Escalar<string>($"SELECT status FROM monthly_fees WHERE resident_id={id} AND period='2027-03-01'"));
        Assert.Equal(300m, Importe(id, "2027-05-01")); // la generada antes del cambio tampoco se recalcula
    }

    // CA3 [error] T-HU02a-3: un valor negativo se rechaza y no cambia nada. El cero queda como pregunta abierta: HU06b/HU06d y el esquema
    // (ck_resident_fee_nonneg) aceptan 0 ("0 o más"), y la spec de HU02a dice "menor o igual a cero". Se resuelve con el jefe/Ramiro, no en el código.
    [Theory]
    [InlineData("-1")]
    [InlineData("-0.01")]
    public async Task HU02a_Guarda_ValorMenorIgualCero_Rechaza(string valor)
    {
        var admin = await Admin();
        var id = Residente();
        var r = await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("monthlyFeeAmount", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.Equal(300m, RupiFactory.Escalar<decimal>($"SELECT monthly_fee_amount FROM residents WHERE id={id}"));
    }

    // CA4 [normal] T-HU02a-4: cartel con la acción y registro en el historial con el antes y el después.
    [Fact]
    public async Task HU02a_Completa_CambioDeCuota_MuestraCartelYEscribeHistorial()
    {
        var admin = await Admin();
        var id = Residente();
        var r = await admin.PutAsJsonAsync($"/api/residents/{id}", Ficha(320m));
        Assert.Contains("Se modificó la ficha de Ana Demo", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());
        var detalle = RupiFactory.Escalar<string>($"SELECT detail::text FROM audit_log WHERE table_name='residents' AND record_id={id} AND action='modificar' ORDER BY id DESC LIMIT 1");
        Assert.Contains("300", detalle);
        Assert.Contains("320", detalle);
    }
}
