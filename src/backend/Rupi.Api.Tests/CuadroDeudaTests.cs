using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU03a (cuadro de deuda, CU33): GET /api/reports/debt?date= y GET /api/reports/fee-compliance?date=. El saldo a una fecha usa la MISMA definición que la
/// cuenta corriente (ADR-012): cuotas con período hasta esa fecha + cargos − pagos con fecha hasta esa fecha; lo posterior no cuenta. Módulo informes, permiso ver.
/// Datos inventados: 3 deudores y 1 al día (spec).</summary>
public class CuadroDeudaTests : IDisposable
{
    private readonly RupiFactory _f;
    private readonly int _unidad, _ana, _beto, _carla, _dani, _eva;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static string N(decimal v) => v.ToString(Inv);

    public CuadroDeudaTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
        _unidad = RupiFactory.Escalar<int>("INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo deuda','residencia',true) RETURNING id");
        _ana = Residente("Ana", true);
        _beto = Residente("Beto", true);
        _carla = Residente("Carla", true);
        _dani = Residente("Dani", true);    // al día
        _eva = Residente("Eva", false);     // dada de baja
    }

    public void Dispose() => _f.Dispose();

    private int Residente(string nombre, bool activo) => RupiFactory.Escalar<int>($"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('{nombre}','Deuda',300,{(activo ? "true" : "false")}) RETURNING id");
    private int Cuota(int residente, decimal importe, string periodo, string estado = "pendiente") => RupiFactory.Escalar<int>(
        $"INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES ({residente},'{periodo}',('{periodo}'::date + 9),'Cuota {periodo}','cuota',{N(importe)},'{estado}') RETURNING id");
    private void Pago(int residente, decimal importe, string fecha) => RupiFactory.Escalar<int>(
        $"INSERT INTO resident_account_entries(resident_id,entry_date,concept,entry_type,amount) VALUES ({residente},'{fecha}','Pago','pago',{N(importe)}) RETURNING id");
    private void Nota(int residente, string texto, string fecha) => RupiFactory.Escalar<int>(
        $"INSERT INTO resident_notes(resident_id,note_date,text,is_debt_detail) VALUES ({residente},'{fecha}','{texto}',false) RETURNING id");

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Ana debe 300 (marzo); Beto debe 500 (300 de marzo y 300 de abril menos 100 pagados); Carla debe 300 con una nota; Dani pagó todo; Eva (de baja) debe 300.</summary>
    private void Datos()
    {
        Cuota(_ana, 300m, "2026-03-01");
        Cuota(_beto, 300m, "2026-03-01"); Cuota(_beto, 300m, "2026-04-01"); Pago(_beto, 100m, "2026-04-05");
        Cuota(_carla, 300m, "2026-03-01"); Nota(_carla, "Dice que paga el viernes", "2026-03-15");
        Cuota(_dani, 300m, "2026-03-01", "pagada"); Pago(_dani, 300m, "2026-03-02");
        Cuota(_eva, 300m, "2026-03-01");
    }

    private static JsonElement Fila(JsonElement j, string nombre) => j.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("residentName").GetString()!.StartsWith(nombre));

    // CA1 [normal] T-HU03a-1: a la fecha elegida se ve el detalle de deudores, con su saldo y sus observaciones.
    [Fact]
    public async Task HU03a_Consulta_FechaElegida_VeDetalleDeudoresObservaciones()
    {
        Datos();
        var r = await (await Admin()).GetAsync("/api/reports/debt?date=2026-04-30");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await Json(r);
        Assert.Equal("2026-04-30", j.GetProperty("date").GetString());
        Assert.Equal(300m, Fila(j, "Ana").GetProperty("balance").GetDecimal());
        Assert.Equal("debe", Fila(j, "Ana").GetProperty("status").GetString());
        Assert.Equal(500m, Fila(j, "Beto").GetProperty("balance").GetDecimal());
        var carla = Fila(j, "Carla");
        Assert.Equal(300m, carla.GetProperty("balance").GetDecimal());
        Assert.Equal("Dice que paga el viernes", carla.GetProperty("observations").EnumerateArray().Single().GetProperty("text").GetString());
        Assert.Equal(300m, Fila(j, "Eva").GetProperty("balance").GetDecimal());   // dada de baja con deuda: figura
        Assert.False(Fila(j, "Eva").GetProperty("isActive").GetBoolean());
        // Total adeudado = suma de los saldos positivos; 4 deudores; orden: el que más debe primero.
        Assert.Equal(1400m, j.GetProperty("totalDebt").GetDecimal());
        Assert.Equal(4, j.GetProperty("debtors").GetInt32());
        Assert.StartsWith("Beto", j.GetProperty("items")[0].GetProperty("residentName").GetString());
    }

    // El saldo es el de esa fecha: lo posterior no cuenta, y las notas posteriores tampoco.
    [Fact]
    public async Task HU03a_Consulta_FechaAnterior_NoCuentaLoPosterior()
    {
        Datos();
        var j = await Json(await (await Admin()).GetAsync("/api/reports/debt?date=2026-03-31"));
        Assert.Equal(300m, Fila(j, "Beto").GetProperty("balance").GetDecimal());  // la cuota de abril y el pago de abril son posteriores
        Assert.Equal(1200m, j.GetProperty("totalDebt").GetDecimal());
        var antes = await Json(await (await Admin()).GetAsync("/api/reports/debt?date=2026-03-10"));
        Assert.Empty(Fila(antes, "Carla").GetProperty("observations").EnumerateArray()); // la nota es del 15/03
    }

    // El saldo de la fecha coincide con el de la cuenta corriente (una sola definición).
    [Fact]
    public async Task HU03a_Consulta_ElSaldoCoincideConLaCuentaCorriente()
    {
        Datos();
        var admin = await Admin();
        var j = await Json(await admin.GetAsync("/api/reports/debt?date=2026-12-18"));
        foreach (var id in new[] { _ana, _beto, _carla, _dani, _eva })
        {
            var cuenta = await Json(await admin.GetAsync($"/api/residents/{id}/account"));
            var fila = j.GetProperty("items").EnumerateArray().FirstOrDefault(i => i.GetProperty("residentId").GetInt32() == id);
            var esperado = cuenta.GetProperty("balance").GetDecimal();
            if (fila.ValueKind == JsonValueKind.Undefined) Assert.Equal(0m, esperado);   // sin deuda y de baja: no figura
            else Assert.Equal(esperado, fila.GetProperty("balance").GetDecimal());
        }
    }

    // CA2 [borde] T-HU03a-2: un residente con saldo 0 figura como al día.
    [Fact]
    public async Task HU03a_Consulta_ResidenteSaldo0_FiguraComoDia()
    {
        Datos();
        var j = await Json(await (await Admin()).GetAsync("/api/reports/debt?date=2026-04-30"));
        var dani = Fila(j, "Dani");
        Assert.Equal(0m, dani.GetProperty("balance").GetDecimal());
        Assert.Equal("al_dia", dani.GetProperty("status").GetString());
        Assert.Equal(1400m, j.GetProperty("totalDebt").GetDecimal());   // el que está al día no suma
    }

    // Un residente dado de baja SIN deuda no figura; uno con saldo a favor figura como tal y no suma a la deuda.
    [Fact]
    public async Task HU03a_Consulta_BajaSinDeudaNoFigura_SaldoAFavorFigura()
    {
        Datos();
        var otra = Residente("Gina", false);
        Cuota(otra, 300m, "2026-03-01", "pagada"); Pago(otra, 300m, "2026-03-02");
        Pago(_ana, 500m, "2026-04-01");   // Ana queda con 200 a favor
        var j = await Json(await (await Admin()).GetAsync("/api/reports/debt?date=2026-04-30"));
        Assert.DoesNotContain(j.GetProperty("items").EnumerateArray(), i => i.GetProperty("residentId").GetInt32() == otra);
        var ana = Fila(j, "Ana");
        Assert.Equal(-200m, ana.GetProperty("balance").GetDecimal());
        Assert.Equal("a_favor", ana.GetProperty("status").GetString());
        Assert.Equal(1100m, j.GetProperty("totalDebt").GetDecimal());
    }

    // CA3 [error] T-HU03a-3: una fecha futura (o faltante o inválida) se rechaza.
    [Fact]
    public async Task HU03a_Consulta_FechaFutura_Rechaza()
    {
        var admin = await Admin();
        var manana = Rupi.Api.Servicios.ReservaService.Hoy().AddDays(1).ToString("yyyy-MM-dd", Inv);
        var r = await admin.GetAsync($"/api/reports/debt?date={manana}");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("La fecha no puede ser futura", (await Json(r)).GetProperty("mensaje").GetString());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/reports/debt?date={Rupi.Api.Servicios.ReservaService.Hoy():yyyy-MM-dd}")).StatusCode);
        foreach (var mala in new[] { "", "?date=", "?date=hoy", "?date=2026-02-30", "?date=1999-12-31", "?date=2101-01-01" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"/api/reports/debt{mala}")).StatusCode);
    }

    // CA4 [normal] T-HU03a-4: el cumplimiento de mensualidades dice, por residente, si pagó la cuota del mes de la fecha.
    [Fact]
    public async Task HU03a_ConsultaCumplimientoMensualidadesReporte_Fecha_VeResidenteSiPago()
    {
        Datos();
        var admin = await Admin();
        // Marzo de 2026: Dani pagó (300 aplicados a su cuota) y Ana, Beto, Carla y Eva no.
        RupiFactory.Escalar<int>("INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) SELECT m.id, f.id, 300 FROM monthly_fees f, (SELECT " +
            $"{Movimiento(300m)} AS id) m WHERE f.resident_id={_dani} RETURNING id");
        var j = await Json(await admin.GetAsync("/api/reports/fee-compliance?date=2026-03-31"));
        Assert.Equal("2026-03", j.GetProperty("period").GetString());
        Assert.True(Fila(j, "Dani").GetProperty("paid").GetBoolean());
        Assert.False(Fila(j, "Ana").GetProperty("paid").GetBoolean());
        Assert.Equal(300m, Fila(j, "Ana").GetProperty("amount").GetDecimal());
        Assert.Equal(1, j.GetProperty("paidCount").GetInt32());
        Assert.Equal(5, j.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/reports/fee-compliance?date=2999-01-01")).StatusCode);
    }

    // Un cobro anulado no cuenta como pago de la cuota.
    [Fact]
    public async Task HU03a_Cumplimiento_UnCobroAnuladoNoCuentaComoPago()
    {
        await Admin();   // crea al administrador (el cobro anulado lo referencia)
        Cuota(_ana, 300m, "2026-03-01");
        var mov = Movimiento(300m, anulado: true);
        var cuota = RupiFactory.Escalar<int>($"SELECT id FROM monthly_fees WHERE resident_id={_ana}");
        RupiFactory.Escalar<int>($"INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES ({mov},{cuota},300) RETURNING id");
        var j = await Json(await (await Admin()).GetAsync("/api/reports/fee-compliance?date=2026-03-31"));
        Assert.False(Fila(j, "Ana").GetProperty("paid").GetBoolean());
    }

    // Un descuento (o cualquier asiento de la cuenta) baja el saldo pero NO es un pago de la cuota: el cumplimiento solo cuenta lo aplicado con cobros no anulados.
    [Fact]
    public async Task HU03a_Cumplimiento_UnDescuentoNoCuentaComoPagoDeLaCuota()
    {
        Cuota(_ana, 300m, "2026-03-01");
        RupiFactory.Escalar<int>($"INSERT INTO resident_account_entries(resident_id,entry_date,concept,entry_type,amount) VALUES ({_ana},'2026-03-05','Descuento','pago',300) RETURNING id");
        var admin = await Admin();
        Assert.False(Fila(await Json(await admin.GetAsync("/api/reports/fee-compliance?date=2026-03-31")), "Ana").GetProperty("paid").GetBoolean());
        Assert.Equal(0m, Fila(await Json(await admin.GetAsync("/api/reports/debt?date=2026-03-31")), "Ana").GetProperty("balance").GetDecimal());   // el saldo sí quedó en cero
    }

    // Paginado como el resto de las listas; el total y la deuda son de todo el informe, no de la página.
    [Fact]
    public async Task HU03a_Consulta_Paginada_LosTotalesSonDeTodoElInforme()
    {
        Datos();
        var j = await Json(await (await Admin()).GetAsync("/api/reports/debt?date=2026-04-30&tamano=2&pagina=2"));
        Assert.Equal(2, j.GetProperty("items").GetArrayLength());
        Assert.Equal(5, j.GetProperty("total").GetInt32());
        Assert.Equal(1400m, j.GetProperty("totalDebt").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await (await Admin()).GetAsync("/api/reports/debt?date=2026-04-30&pagina=x")).StatusCode);
    }

    [Fact]
    public async Task HU03a_Consulta_UsuarioSinPermisoVerInformes_Rechaza()
    {
        var admin = await Admin();
        async Task<HttpClient> Con(string u, string modulo, bool ver, bool mod)
        {
            var id = await _f.CrearUsuario(admin, u, "ClaveDePrueba-2026");
            await _f.Permisos(admin, id, modulo, ver, mod);
            return await _f.ClienteConSesion(u, "ClaveDePrueba-2026");
        }
        foreach (var ruta in new[] { "/api/reports/debt?date=2026-03-31", "/api/reports/fee-compliance?date=2026-03-31" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await (await Con("d_cuotas" + ruta.Length, "cuotas", true, true)).GetAsync(ruta)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync(ruta)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.OK, (await (await Con("d_inf", "informes", true, false)).GetAsync("/api/reports/debt?date=2026-03-31")).StatusCode);
    }

    private int Unidad(string nombre) => RupiFactory.Escalar<int>($"INSERT INTO business_units(name,unit_type,is_active) VALUES ('{nombre}','residencia',true) RETURNING id");
    private void Cama(int residente, int unidad, string desde, string? hasta = null)
    {
        var hab = RupiFactory.Escalar<int>($"INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES ({unidad},'H{residente}','doble','femenino') RETURNING id");
        var cama = RupiFactory.Escalar<int>($"INSERT INTO beds(room_id,number,is_active) VALUES ({hab},'C{residente}',true) RETURNING id");
        RupiFactory.Escalar<int>($"INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES ({residente},{cama},'{desde}',{(hasta is null ? "NULL" : $"'{hasta}'")}) RETURNING id");
    }

    // Prototipo P-08: el cuadro lleva la residencia de cada residente (la de su cama a esa fecha) y se puede filtrar por residencia; el total es el del filtro.
    [Fact]
    public async Task HU03a_Consulta_LlevaLaResidenciaDeCadaResidente_YFiltraPorResidencia()
    {
        Datos();
        var uno = Unidad("Residencia demo 1"); var dos = Unidad("Residencia demo 2");
        Cama(_ana, uno, "2026-01-01");
        Cama(_beto, dos, "2026-01-01");
        Cama(_carla, uno, "2026-01-01", "2026-03-20");   // se fue antes de la fecha consultada: sin residencia vigente
        var admin = await Admin();
        var j = await Json(await admin.GetAsync("/api/reports/debt?date=2026-04-30"));
        Assert.Equal(uno, Fila(j, "Ana").GetProperty("unitId").GetInt32());
        Assert.Equal("Residencia demo 1", Fila(j, "Ana").GetProperty("unitName").GetString());
        Assert.Equal("Residencia demo 2", Fila(j, "Beto").GetProperty("unitName").GetString());
        Assert.Equal(JsonValueKind.Null, Fila(j, "Carla").GetProperty("unitId").ValueKind);
        Assert.Equal(JsonValueKind.Null, Fila(j, "Carla").GetProperty("unitName").ValueKind);
        // En marzo (antes de la salida de Carla el 20/03 no: el 31/03 ya no está) y en una fecha en que sí estaba:
        var antes = await Json(await admin.GetAsync("/api/reports/debt?date=2026-03-15"));
        Assert.Equal("Residencia demo 1", Fila(antes, "Carla").GetProperty("unitName").GetString());
        // Filtro por residencia: solo esa residencia, con su total, su cantidad de deudores y sin los residentes sin residencia.
        var f = await Json(await admin.GetAsync($"/api/reports/debt?date=2026-04-30&unitId={uno}"));
        Assert.Equal(1, f.GetProperty("total").GetInt32());
        Assert.Equal(300m, f.GetProperty("totalDebt").GetDecimal());
        Assert.Equal("Ana", f.GetProperty("items")[0].GetProperty("residentName").GetString()![..3]);
        var g = await Json(await admin.GetAsync($"/api/reports/debt?date=2026-04-30&unitId={dos}"));
        Assert.Equal(500m, g.GetProperty("totalDebt").GetDecimal());
        foreach (var mala in new[] { "x", "0", "-1" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"/api/reports/debt?date=2026-04-30&unitId={mala}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/reports/debt?date=2026-04-30&unitId=999999")).StatusCode);
    }

    // Un select con la opción «Todas» manda unitId vacío: significa todas las residencias (igual que en el cuadro mensual).
    [Fact]
    public async Task HU03a_Consulta_ResidenciaVacia_EsTodas()
    {
        Datos();
        var admin = await Admin();
        var sin = await Json(await admin.GetAsync("/api/reports/debt?date=2026-04-30"));
        var r = await admin.GetAsync("/api/reports/debt?date=2026-04-30&unitId=");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var vacio = await Json(r);
        Assert.Equal(sin.GetProperty("totalDebt").GetDecimal(), vacio.GetProperty("totalDebt").GetDecimal());
        Assert.Equal(sin.GetProperty("total").GetInt32(), vacio.GetProperty("total").GetInt32());
    }

    private int Movimiento(decimal importe, bool anulado = false)
    {
        var g = RupiFactory.Escalar<int>("INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos deuda',false,true,true) RETURNING id");
        var op = RupiFactory.Escalar<int>($"INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES ({g},'Cobro deuda',true,true) RETURNING id");
        var mon = RupiFactory.Escalar<int>("INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino') ON CONFLICT DO NOTHING RETURNING id");
        var voided = anulado ? ",'2026-03-09 10:00',1" : ",NULL,NULL";
        return RupiFactory.Escalar<int>($"INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided,voided_at,voided_by) VALUES ({_unidad},{op},{mon},'2026-03-02','efectivo',{N(importe)},{(anulado ? "true" : "false")}{voided}) RETURNING id");
    }
}
