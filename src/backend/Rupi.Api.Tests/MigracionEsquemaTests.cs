using Npgsql;
using Rupi.Api.Servicios;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>
/// Una base creada con el schema.sql inicial (antes de las restricciones, de revoked_tokens y de los índices únicos del 13/12)
/// queda igual a schema.sql después de aplicar las migraciones. Si tiene datos que violan una regla nueva, el arranque corta
/// con un mensaje claro (tabla, regla y cantidad de filas) y no deja nada a medias. Se arma en un esquema aparte ("vieja").
/// </summary>
public class MigracionEsquemaTests : IDisposable
{
    /// <summary>El esquema "vieja" no queda en la base: otras pruebas cuentan tablas en toda la base.</summary>
    public void Dispose() => Sql("DROP SCHEMA IF EXISTS vieja CASCADE");

    private static string Vieja => RupiFactory.Conexion + ";Search Path=vieja,public";

    private static void Sql(string sql, string? conexion = null)
    {
        using var cn = new NpgsqlConnection(conexion ?? RupiFactory.Conexion);
        cn.Open();
        using var cmd = new NpgsqlCommand(sql, cn);
        cmd.ExecuteNonQuery();
    }

    private static string Texto(string sql)
    {
        using var cn = new NpgsqlConnection(RupiFactory.Conexion);
        cn.Open();
        using var cmd = new NpgsqlCommand(sql, cn);
        return (string?)cmd.ExecuteScalar() ?? "";
    }

    /// <summary>public = schema.sql actual; vieja = el schema.sql inicial (fixture) sin migraciones.</summary>
    private static void PrepararBaseVieja()
    {
        RupiFactory.ReiniciarBase();
        var inicial = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "schema-inicial-12-13.sql"));
        Sql("DROP SCHEMA IF EXISTS vieja CASCADE; CREATE SCHEMA vieja; SET search_path = vieja, public;\n" + inicial);
    }

    private static string Huella(string esquema) => Texto($@"
        SELECT (SELECT string_agg(tablename, ',' ORDER BY tablename) FROM pg_tables WHERE schemaname = '{esquema}' AND tablename <> 'schema_migrations')
          || E'\n' || (SELECT string_agg(c.relname || '.' || k.conname || '.' || regexp_replace(pg_get_constraintdef(k.oid), '(vieja|public)\.', '', 'g'), '|' ORDER BY c.relname, k.conname)
               FROM pg_constraint k JOIN pg_class c ON c.oid = k.conrelid JOIN pg_namespace n ON n.oid = c.relnamespace
               WHERE n.nspname = '{esquema}' AND c.relname <> 'schema_migrations')
          || E'\n' || (SELECT string_agg(tablename || '.' || indexname || '.' || regexp_replace(indexdef, '(vieja|public)\.', '', 'g'), '|' ORDER BY tablename, indexname)
               FROM pg_indexes WHERE schemaname = '{esquema}' AND tablename <> 'schema_migrations')");

    [Fact]
    public async Task Aplica_BaseAnteriorAlTrece_QuedaIgualASchemaSql()
    {
        PrepararBaseVieja();
        Assert.NotEqual(Huella("public"), Huella("vieja"));
        await Migraciones.Aplicar(Vieja);
        Assert.Equal(Huella("public"), Huella("vieja"));
        // Dos veces no cambia nada.
        await Migraciones.Aplicar(Vieja);
        Assert.Equal(Huella("public"), Huella("vieja"));
        Assert.Equal("1", Texto("SELECT count(*)::text FROM vieja.schema_migrations WHERE id = '002-esquema-hasta-13-12'"));
    }

    // Decidido 18/12: la cuota mensual del residente es mayor a 0. La migración 003 reemplaza ck_resident_fee_nonneg (>= 0) por ck_resident_fee_pos (> 0).
    [Fact]
    public async Task Aplica_CuotaDeResidente_QuedaMayorACero_YDosVecesNoCambiaNada()
    {
        PrepararBaseVieja();
        await Migraciones.Aplicar(Vieja);
        Assert.Equal("1", Texto("SELECT count(*)::text FROM pg_constraint WHERE conname = 'ck_resident_fee_pos' AND connamespace = 'vieja'::regnamespace"));
        Assert.Equal("0", Texto("SELECT count(*)::text FROM pg_constraint WHERE conname = 'ck_resident_fee_nonneg' AND connamespace = 'vieja'::regnamespace"));
        await Migraciones.Aplicar(Vieja);
        Assert.Equal("1", Texto("SELECT count(*)::text FROM vieja.schema_migrations WHERE id = '003-cuota-del-residente-mayor-a-cero'"));
        Assert.Equal(Huella("public"), Huella("vieja"));
    }

    [Fact]
    public async Task Aplica_ResidenteConCuotaCero_CortaConTablaReglaYCantidad_SinCorregirNada()
    {
        PrepararBaseVieja();
        await Migraciones.Aplicar(Vieja); // llega hasta la 002 con el esquema nuevo: se arma el caso con la regla vieja
        Sql("ALTER TABLE vieja.residents DROP CONSTRAINT ck_resident_fee_pos; ALTER TABLE vieja.residents ADD CONSTRAINT ck_resident_fee_nonneg CHECK (monthly_fee_amount >= 0);" +
            "DELETE FROM vieja.schema_migrations WHERE id = '003-cuota-del-residente-mayor-a-cero';" +
            "INSERT INTO vieja.residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Demo',0,true),('Beto','Demo',0,true),('Cata','Demo',300,true)");
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Migraciones.Aplicar(Vieja));
        Assert.Contains("residents", ex.Message);
        Assert.Contains("2 fila", ex.Message);
        Assert.Contains("mayor a 0", ex.Message);
        // No se corrigió nada en silencio: los datos siguen como estaban y la regla vieja sigue puesta.
        Assert.Equal("2", Texto("SELECT count(*)::text FROM vieja.residents WHERE monthly_fee_amount = 0"));
        Assert.Equal("0", Texto("SELECT count(*)::text FROM vieja.schema_migrations WHERE id = '003-cuota-del-residente-mayor-a-cero'"));
    }

    [Fact]
    public async Task Aplica_UsuariosQueSoloDifierenEnMayusculas_CortaConTablaReglaYCantidad()
    {
        PrepararBaseVieja();
        Sql("INSERT INTO vieja.users(user_name,password_hash,is_admin,is_active) VALUES ('Ana','x',false,true),('ANA','x',false,true),('Beto','x',false,true)");
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Migraciones.Aplicar(Vieja));
        Assert.Contains("users", ex.Message);
        Assert.Contains("2 fila", ex.Message);
        Assert.Contains("mayúsculas", ex.Message);
        // Nada quedó a medias: ni la restricción ni el registro de la migración.
        Assert.Equal("0", Texto("SELECT count(*)::text FROM vieja.schema_migrations WHERE id = '002-esquema-hasta-13-12'"));
        Assert.Equal("0", Texto("SELECT count(*)::text FROM pg_class WHERE relname = 'revoked_tokens' AND relnamespace = 'vieja'::regnamespace"));
    }

    [Fact]
    public async Task Aplica_CuotaDeResidenteNegativa_CortaConTablaReglaYCantidad()
    {
        PrepararBaseVieja();
        Sql("INSERT INTO vieja.residents(first_name,last_name,monthly_fee_amount,is_active) VALUES ('Ana','Demo',-5,true)");
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Migraciones.Aplicar(Vieja));
        Assert.Contains("residents", ex.Message);
        Assert.Contains("1 fila", ex.Message);
        Assert.DoesNotContain("permiso", ex.Message);
    }
}
