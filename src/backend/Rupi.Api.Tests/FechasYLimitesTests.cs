using System.Net;
using System.Net.Http.Json;
using System.Text;
using Rupi.Api.Servicios;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>D12: toda fecha, número y texto tiene límites también en el backend. Las fechas valen de 2000-01-01 a 2100-12-31
/// (mismo rango que el calendario de la pantalla); fuera de eso, 400 en español y nunca 500. Datos inventados.</summary>
public class FechasYLimitesTests : IDisposable
{
    private readonly RupiFactory _f;
    private static readonly DateOnly Antes = new(1999, 12, 31), Despues = new(2101, 1, 1), Min = new(2000, 1, 1), Max = new(2100, 12, 31);

    public FechasYLimitesTests() { RupiFactory.ReiniciarBase(); _f = new RupiFactory(); }
    public void Dispose() => _f.Dispose();
    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private static bool Menciona(FluentValidation.Results.ValidationResult r, string texto) =>
        r.Errors.Any(e => e.ErrorMessage.Contains(texto, StringComparison.OrdinalIgnoreCase));

    private static MovimientoCajaRequest Mov(DateOnly f, decimal importe = 100m) =>
        new(1, 1, 1, f, importe, null, null, null, "Concepto de prueba", null);

    [Theory]
    [InlineData(1999, 12, 31, true)] [InlineData(2101, 1, 1, true)] [InlineData(2000, 1, 1, false)] [InlineData(2100, 12, 31, false)]
    public void Caja_LaFechaDebeEstarEntre2000Y2100(int a, int m, int d, bool rechaza)
        => Assert.Equal(rechaza, Menciona(new MovimientoCajaValidator().Validate(Mov(new(a, m, d))), "entre el 01/01/2000"));

    [Theory]
    [InlineData(1999, 12, 31, true)] [InlineData(2101, 1, 1, true)] [InlineData(2027, 3, 1, false)]
    public void Impuestos_PeriodoYVencimientoDebenEstarEntre2000Y2100(int a, int m, int d, bool rechaza)
    {
        var f = new DateOnly(a, m, d);
        var v = new CargarPeriodoValidator();
        Assert.Equal(rechaza, Menciona(v.Validate(new CargarPeriodoRequest(f, new DateOnly(2027, 3, 10), 10m)), "período"));
        Assert.Equal(rechaza, Menciona(v.Validate(new CargarPeriodoRequest(new DateOnly(2027, 3, 1), f, 10m)), "vencimiento"));
    }

    [Theory]
    [InlineData(1999, 12, 31, true)] [InlineData(2101, 1, 1, true)] [InlineData(2027, 3, 1, false)]
    public void Residente_LaFechaDeIngresoDebeEstarEntre2000Y2100(int a, int m, int d, bool rechaza)
    {
        var r = new AltaResidenteRequest("Nombre", "Apellido", null, null, null, 100m, 1, new DateOnly(a, m, d));
        Assert.Equal(rechaza, Menciona(new AltaResidenteValidator().Validate(r), "fecha de ingreso"));
    }

    [Theory]
    [InlineData("from=1999-12-31&to=2000-01-31")] [InlineData("from=2100-12-01&to=2101-01-01")]
    public async Task Ocupacion_FueraDeRango_Da400EnEspanol(string consulta)
    {
        var r = await (await Admin()).GetAsync($"/api/beds/occupancy?{consulta}");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("fecha", await r.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Ocupacion_ElTopeEs366Dias()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/beds/occupancy?from=2027-01-01&to=2027-12-31")).StatusCode);
        var r = await admin.GetAsync("/api/beds/occupancy?from=2000-01-01&to=2100-12-31");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("366", await r.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/api/beds/occupancy?from=275760-01-01&to=275760-12-31")]
    public async Task Fecha_ConAnioDeSeisDigitos_Da400NuncaUn500(string url)
        => Assert.Equal(HttpStatusCode.BadRequest, (await (await Admin()).GetAsync(url)).StatusCode);

    [Theory]
    [InlineData("/api/cash-movements", "movementDate")]
    [InlineData("/api/residents", "startDate")]
    public async Task Cuerpo_ConAnioDeSeisDigitos_Da400NuncaUn500(string url, string campo)
    {
        var json = $"{{\"{campo}\":\"275760-01-01\",\"amount\":10,\"monthlyFeeAmount\":10}}";
        var r = await (await Admin()).PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Cuerpo_DeImpuestos_ConAnioDeSeisDigitos_Da400NuncaUn500()
    {
        var json = "{\"period\":\"275760-01-01\",\"dueDate\":\"275760-01-10\",\"amount\":10}";
        var r = await (await Admin()).PostAsync("/api/tax-services/1/charges", new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.True((int)r.StatusCode is 400 or 404, $"respondió {(int)r.StatusCode}");
    }

    [Fact]
    public void Contrasena_DeMasDe128Caracteres_SeRechazaAlCrearUsuario()
    {
        var v = new CrearUsuarioValidator().Validate(new CrearUsuarioRequest("usuario_prueba", new string('a', 129) + "Z9"));
        Assert.True(Menciona(v, "128"));
        Assert.False(Menciona(new CrearUsuarioValidator().Validate(new CrearUsuarioRequest("usuario_prueba", "Clave-valida-2026")), "128"));
    }

    [Fact]
    public async Task Login_ConContrasenaDeMasDe128Caracteres_Da400SinHashear()
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = RupiFactory.AdminUser, password = new string('a', 129) });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public void Caja_ElImporteNoAdmiteMasDe10Enteros()
        => Assert.True(Menciona(new MovimientoCajaValidator().Validate(Mov(new(2026, 12, 10), 12345678901m)), "importe"));

    // Observaciones del probador (14/12): la caja no acepta fechas a más de un año hacia adelante y el vencimiento no puede ser anterior al período.
    [Fact]
    public void Caja_LaFechaNoPuedeSerMasDeUnAnioFutura()
    {
        var hoy = ReservaService.Hoy();
        Assert.False(Menciona(new MovimientoCajaValidator().Validate(Mov(hoy.AddYears(1))), "futura"));
        Assert.True(Menciona(new MovimientoCajaValidator().Validate(Mov(hoy.AddYears(1).AddDays(1))), "futura"));
        Assert.False(Menciona(new MovimientoCajaValidator().Validate(Mov(hoy.AddDays(-30))), "futura"));
    }

    [Fact]
    public void Impuestos_ElVencimientoNoPuedeSerAnteriorAlPeriodo()
    {
        var v = new CargarPeriodoValidator();
        Assert.True(Menciona(v.Validate(new CargarPeriodoRequest(new DateOnly(2027, 3, 1), new DateOnly(2027, 2, 28), 10m)), "anterior al período"));
        Assert.False(Menciona(v.Validate(new CargarPeriodoRequest(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), 10m)), "anterior al período"));
        Assert.False(Menciona(v.Validate(new CargarPeriodoRequest(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 10), 10m)), "anterior al período"));
    }
}
