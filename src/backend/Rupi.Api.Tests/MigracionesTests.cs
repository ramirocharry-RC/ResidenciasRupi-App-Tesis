using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Rupi.Api.Servicios;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Una base que ya existe (Neon, un volumen viejo de la demo) no vuelve a correr schema.sql: las migraciones de
/// src/db/migraciones se aplican al arrancar la API, una sola vez cada una, y registradas en schema_migrations (ADR-011).
/// </summary>
public class MigracionesTests
{
    private static void Sql(string sql)
    {
        using var cn = new NpgsqlConnection(RupiFactory.Conexion);
        cn.Open();
        using var cmd = new NpgsqlCommand(sql, cn);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Base "vieja": el schema.sql de antes de unaccent (sin extensión ni tabla de control).</summary>
    private static void BaseVieja()
    {
        RupiFactory.ReiniciarBase();
        Sql("DROP EXTENSION unaccent; DROP TABLE IF EXISTS schema_migrations;");
    }

    [Fact]
    public async Task Arranca_BaseExistenteSinUnaccent_AplicaLaMigracionYLaBusquedaIgnoraTildes()
    {
        BaseVieja();
        RupiFactory.Escalar<int>("INSERT INTO residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Peña',1000,true) RETURNING id");
        using var f = new RupiFactory();
        var admin = await f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        var r = await admin.GetFromJsonAsync<JsonElement>("/api/residents?buscar=pena");
        Assert.Equal(1, r.GetProperty("total").GetInt32());
        Assert.True(RupiFactory.Escalar<long>("SELECT count(*) FROM schema_migrations WHERE id = '001-unaccent'") == 1);
    }

    [Fact]
    public async Task Aplica_DosVeces_NoRompeNiDuplicaElRegistro()
    {
        BaseVieja();
        var cadena = RupiFactory.Conexion;
        await Migraciones.Aplicar(cadena);
        await Migraciones.Aplicar(cadena);
        Assert.Equal(1L, RupiFactory.Escalar<long>("SELECT count(*) FROM schema_migrations WHERE id = '001-unaccent'"));
        Assert.Equal(1L, RupiFactory.Escalar<long>("SELECT count(*) FROM pg_extension WHERE extname = 'unaccent'"));
    }

    [Fact]
    public async Task Aplica_SinPermisoOBaseInalcanzable_FallaConMensajeClaro()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Migraciones.Aplicar("Host=localhost;Port=1;Database=no_existe;Username=x;Password=y;Timeout=2"));
        Assert.Contains("migraciones", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
