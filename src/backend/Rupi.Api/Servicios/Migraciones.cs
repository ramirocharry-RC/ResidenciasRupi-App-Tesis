using System.Reflection;
using Npgsql;

namespace Rupi.Api.Servicios;

/// <summary>
/// Migraciones de una base que ya existe (ADR-011). schema.sql solo corre con la base vacía; los archivos de
/// src/db/migraciones (001-..., 002-...) van incrustados en la API y se aplican al arrancar, en orden, una sola vez cada
/// uno, con su registro en schema_migrations (id y fecha). Cada una es idempotente y corre en su propia transacción.
/// </summary>
public static class Migraciones
{
    public static async Task Aplicar(string? conexion)
    {
        try
        {
            await using var cn = new NpgsqlConnection(conexion);
            await cn.OpenAsync();
            await Ejecutar(cn, "CREATE TABLE IF NOT EXISTS schema_migrations (id varchar(100) PRIMARY KEY, applied_at timestamp NOT NULL DEFAULT now())");
            var asm = Assembly.GetExecutingAssembly();
            foreach (var recurso in asm.GetManifestResourceNames().Where(n => n.EndsWith(".sql")).OrderBy(n => n, StringComparer.Ordinal))
            {
                var id = recurso[..^4][(recurso[..^4].LastIndexOf(".migraciones.", StringComparison.Ordinal) + ".migraciones.".Length)..];
                await using var tx = await cn.BeginTransactionAsync();
                // Una migración a la vez aunque arranquen dos instancias: candado hasta el fin de la transacción.
                await Ejecutar(cn, "SELECT pg_advisory_xact_lock(7340001)", tx);
                await using (var existe = new NpgsqlCommand("SELECT 1 FROM schema_migrations WHERE id = @id", cn, tx))
                {
                    existe.Parameters.AddWithValue("id", id);
                    if (await existe.ExecuteScalarAsync() is not null) continue;
                }
                using var lector = new StreamReader(asm.GetManifestResourceStream(recurso)!);
                try
                {
                    await Ejecutar(cn, await lector.ReadToEndAsync(), tx);
                }
                catch (PostgresException ex)
                {
                    // Sin permiso (42501 y similares) se explica qué hace falta; un dato que viola una regla nueva se informa tal cual.
                    var permiso = ex.SqlState is PostgresErrorCodes.InsufficientPrivilege or PostgresErrorCodes.FeatureNotSupported
                        ? " El usuario de la base necesita permiso para ejecutarla (por ejemplo, ser dueño de la base para crear la extensión unaccent)."
                        : "";
                    throw new InvalidOperationException($"No se pudo aplicar la migración {id}: {ex.MessageText}{permiso}", ex);
                }
                await using var reg = new NpgsqlCommand("INSERT INTO schema_migrations(id) VALUES (@id)", cn, tx);
                reg.Parameters.AddWithValue("id", id);
                await reg.ExecuteNonQueryAsync();
                await tx.CommitAsync();
            }
        }
        catch (InvalidOperationException) { throw; }
        catch (Exception ex) when (ex is NpgsqlException or System.Net.Sockets.SocketException or TimeoutException)
        {
            throw new InvalidOperationException($"No se pudieron aplicar las migraciones de la base: {ex.Message}", ex);
        }
    }

    private static async Task Ejecutar(NpgsqlConnection cn, string sql, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand(sql, cn, tx);
        await cmd.ExecuteNonQueryAsync();
    }
}
