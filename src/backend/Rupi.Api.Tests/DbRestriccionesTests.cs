using Npgsql;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>Restricciones de la base de datos: la última defensa de los datos aunque falle una validación del servicio o de la pantalla.</summary>
public class DbRestriccionesTests : IDisposable
{
    public DbRestriccionesTests()
    {
        RupiFactory.ReiniciarBase();
        Ejecutar(@"INSERT INTO business_units(name, unit_type, is_active) VALUES ('Residencia de prueba','residencia',true);
                   INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Persona','De Prueba',1000,true);
                   INSERT INTO rooms(business_unit_id, number, room_type) VALUES (1,'1','doble');
                   INSERT INTO beds(room_id, number, is_active) VALUES (1,'A',true);
                   INSERT INTO currencies(code,name) VALUES ('ARS','Peso');
                   INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Ingresos',false,true,true);
                   INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES (1,'Cuota',true,true);");
    }

    public void Dispose() { }

    private static void Ejecutar(string sql)
    {
        using var cn = new NpgsqlConnection(RupiFactory.Conexion);
        cn.Open();
        using var cmd = new NpgsqlCommand(sql, cn);
        cmd.ExecuteNonQuery();
    }

    /// <summary>La base debe rechazar la sentencia con el código de error indicado (23514 = CHECK, 23505 = UNIQUE).</summary>
    private static void Rechaza(string sqlState, string sql)
    {
        var ex = Assert.Throws<PostgresException>(() => Ejecutar(sql));
        Assert.Equal(sqlState, ex.SqlState);
    }

    private const string MovimientoValido =
        "INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided) VALUES (1,1,1,'2026-12-01','efectivo',{0},false)";

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public void CajaMovimiento_ConImporteCeroONegativo_SeRechaza(string importe) =>
        Rechaza("23514", string.Format(MovimientoValido, importe));

    [Fact]
    public void CajaMovimiento_Anulado_ExigeFechaYUsuarioQueAnula() =>
        Rechaza("23514", "INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,channel,amount,is_voided) VALUES (1,1,1,'2026-12-01','efectivo',10,true)");

    [Theory]
    [InlineData("-1")]
    [InlineData("0")]
    public void Residente_ConCuotaMensualCeroONegativa_SeRechaza(string cuota) =>
        Rechaza("23514", $"INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('A','B',{cuota},true)");

    [Fact]
    public void Cuota_ConImporteNegativo_SeRechaza() =>
        Rechaza("23514", "INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES (1,'2026-12-01','2026-12-10','Cuota','cuota',-1,'pendiente')");

    [Fact]
    public void Cuota_ConVencimientoAnteriorAlPeriodo_SeRechaza() =>
        Rechaza("23514", "INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES (1,'2026-12-01','2026-11-30','Cuota','cuota',100,'pendiente')");

    [Fact]
    public void Asignacion_ConFinAnteriorAlInicio_SeRechaza() =>
        Rechaza("23514", "INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES (1,1,'2026-12-10','2026-12-01')");

    [Fact]
    public void Reserva_ConAnioFueraDeRango_SeRechaza() =>
        Rechaza("23514", "INSERT INTO bed_reservations(resident_id,bed_id,reservation_year,reservation_date) VALUES (1,1,1900,'2026-12-01')");

    [Fact]
    public void Habitacion_ConNumeroRepetidoEnLaMismaResidencia_SeRechaza() =>
        Rechaza("23505", "INSERT INTO rooms(business_unit_id, number, room_type) VALUES (1,'1','simple')");

    [Fact]
    public void Cama_ConNumeroRepetidoEnLaMismaHabitacion_SeRechaza() =>
        Rechaza("23505", "INSERT INTO beds(room_id, number, is_active) VALUES (1,'A',true)");

    [Fact]
    public void Moneda_ConCodigoEnMinusculas_SeRechaza() =>
        Rechaza("23514", "INSERT INTO currencies(code,name) VALUES ('usd','Dólar')");

    [Fact]
    public void Usuario_ConNombreDeMasDe20Caracteres_SeRechaza() =>
        Rechaza("23514", "INSERT INTO users(user_name,password_hash,is_admin,is_active) VALUES ('nombre_de_usuario_muy_largo','x',false,true)");

    [Fact]
    public void Usuario_ConNombreVacioOConEspaciosAlBorde_SeRechaza()
    {
        Rechaza("23514", "INSERT INTO users(user_name,password_hash,is_admin,is_active) VALUES ('','x',false,true)");
        Rechaza("23514", "INSERT INTO users(user_name,password_hash,is_admin,is_active) VALUES (' ana ','x',false,true)");
    }

    [Fact]
    public void AplicacionDePago_RepetidaParaElMismoMovimientoYCuota_SeRechaza()
    {
        Ejecutar(string.Format(MovimientoValido, "100"));
        Ejecutar("INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES (1,'2026-12-01','2026-12-10','Cuota','cuota',100,'pendiente')");
        Ejecutar("INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES (1,1,50)");
        Rechaza("23505", "INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES (1,1,50)");
    }

    [Fact]
    public void Movimientos_ValidosSeAceptan_ParaQueLasRestriccionesNoBloqueenElUsoNormal()
    {
        Ejecutar(string.Format(MovimientoValido, "100.50"));
        Ejecutar("INSERT INTO users(user_name,password_hash,is_admin,is_active) VALUES ('ana_test','x',false,true)");
        Ejecutar("INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES (1,1,'2026-12-01','2026-12-31')");
    }
}
