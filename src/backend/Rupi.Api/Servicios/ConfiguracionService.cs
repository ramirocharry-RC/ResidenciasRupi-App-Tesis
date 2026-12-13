using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// Catálogos de Configuración: grupos y operaciones de caja (HU17a), monedas y cuentas bancarias (HU17b).
/// Nada se borra físicamente: lo que está en uso se rechaza y lo demás se inactiva (RNF03).
/// Cada alta o cambio escribe una fila en audit_log en la misma transacción.
/// </summary>
public class ConfiguracionService(RupiDbContext db)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    // ---------------- Grupos de operaciones (HU17a)

    /// <summary>Lista de administración paginada (20 por defecto, tope 100). Los selectores ("disponibles") siguen completos.</summary>
    public Task<ListaPaginada<object>> ListaGrupos(int pagina, int tamano) =>
        Paginacion.Paginar(db.GruposOperacionCaja.AsNoTracking().OrderBy(g => g.Name).ThenBy(g => g.Id),
            g => (object)new { g.Id, g.Name, g.IsHeader, g.IsIncome, g.IsActive }, pagina, tamano);

    public async Task<object> Grupos(bool soloDisponibles) =>
        await db.GruposOperacionCaja.AsNoTracking()
            .Where(g => !soloDisponibles || g.IsActive)
            .OrderBy(g => g.Name).ThenBy(g => g.Id)
            .Select(g => new { g.Id, g.Name, g.IsHeader, g.IsIncome, g.IsActive })
            .ToListAsync();

    public async Task<Resultado> CrearGrupo(int actorId, CrearGrupoRequest p)
    {
        var g = new GrupoOperacionCaja { Name = p.Name!.Trim(), IsHeader = p.IsHeader ?? false, IsIncome = p.IsIncome!.Value, IsActive = true };
        if (await db.GruposOperacionCaja.AnyAsync(x => x.Name.ToLower() == g.Name.ToLower())) return NombreRepetido("un grupo", g.Name);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.GruposOperacionCaja.Add(g);
            await db.SaveChangesAsync();
            await Auditar(actorId, "crear", "cash_operation_groups", g.Id, new { name = g.Name, is_header = g.IsHeader, is_income = g.IsIncome, is_active = true });
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex) when (EsDuplicado(ex)) { return NombreRepetido("un grupo", g.Name); }
        return new Resultado(201, new { id = g.Id, mensaje = $"Se agregó el grupo {g.Name}" });
    }

    public async Task<Resultado> EditarGrupo(int actorId, int id, EditarGrupoRequest p)
    {
        var g = await db.GruposOperacionCaja.FindAsync(id);
        if (g is null) return new Resultado(404, new { mensaje = "El grupo no existe" });

        var nombre = p.Name!.Trim();
        if (await db.GruposOperacionCaja.AnyAsync(x => x.Id != id && x.Name.ToLower() == nombre.ToLower())) return NombreRepetido("un grupo", nombre);
        // Ingreso o egreso se deriva del grupo: con movimientos de caja no se puede cambiar (el histórico no puede cambiar de signo).
        if (g.IsIncome != p.IsIncome!.Value
            && await (from m in db.MovimientosCaja join o in db.OperacionesCaja on m.CashOperationId equals o.Id where o.CashOperationGroupId == id select m.Id).AnyAsync())
            return new Resultado(409, new { mensaje = $"El grupo {g.Name} tiene movimientos de caja: no se puede cambiar entre ingreso y egreso" });
        var cambios = new Cambios();
        cambios.Anotar("name", g.Name, nombre, v => g.Name = v);
        cambios.Anotar("is_header", g.IsHeader, p.IsHeader!.Value, v => g.IsHeader = v);
        cambios.Anotar("is_income", g.IsIncome, p.IsIncome!.Value, v => g.IsIncome = v);
        var accion = cambios.Anotar("is_active", g.IsActive, p.IsActive!.Value, v => g.IsActive = v);
        try { return await GuardarCambios(actorId, "cash_operation_groups", g.Id, cambios, accion, $"el grupo {g.Name}"); }
        catch (DbUpdateException ex) when (EsDuplicado(ex)) { return NombreRepetido("un grupo", nombre); }
    }

    // ---------------- Operaciones de caja (HU17a)

    public async Task<ListaPaginada<object>> ListaOperaciones(int pagina, int tamano)
    {
        var consulta = from o in db.OperacionesCaja.AsNoTracking()
                       join g in db.GruposOperacionCaja.AsNoTracking() on o.CashOperationGroupId equals g.Id
                       orderby g.Name, o.Name, o.Id
                       select new { o.Id, o.CashOperationGroupId, GroupName = g.Name, o.Name, o.IsCash, g.IsIncome, o.IsActive };
        var total = await consulta.CountAsync();
        var items = await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return new ListaPaginada<object>(items.Cast<object>().ToList(), total, pagina, tamano);
    }

    public async Task<object> Operaciones(bool soloDisponibles) =>
        await (from o in db.OperacionesCaja.AsNoTracking()
               join g in db.GruposOperacionCaja.AsNoTracking() on o.CashOperationGroupId equals g.Id
               // Disponible para registrar caja: la operación activa y su grupo también (un grupo inactivo deja de ofrecerse).
               where !soloDisponibles || (o.IsActive && g.IsActive)
               orderby g.Name, o.Name, o.Id
               select new { o.Id, o.CashOperationGroupId, GroupName = g.Name, o.Name, o.IsCash, g.IsIncome, o.IsActive })
            .ToListAsync();

    public async Task<Resultado> CrearOperacion(int actorId, CrearOperacionRequest p)
    {
        var g = await db.GruposOperacionCaja.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.CashOperationGroupId);
        if (g is null) return new Resultado(400, new { mensaje = "El grupo elegido no existe" });
        if (!g.IsActive) return GrupoInactivo(g);

        var o = new OperacionCaja { CashOperationGroupId = g.Id, Name = p.Name!.Trim(), IsCash = p.IsCash!.Value, IsActive = true };
        if (await db.OperacionesCaja.AnyAsync(x => x.Name.ToLower() == o.Name.ToLower())) return NombreRepetido("una operación", o.Name);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.OperacionesCaja.Add(o);
            await db.SaveChangesAsync();
            await Auditar(actorId, "crear", "cash_operations", o.Id, new { cash_operation_group_id = g.Id, name = o.Name, is_cash = o.IsCash, is_active = true });
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex) when (EsDuplicado(ex)) { return NombreRepetido("una operación", o.Name); }
        return new Resultado(201, new { id = o.Id, mensaje = $"Se agregó la operación {o.Name} en el grupo {g.Name}" });
    }

    public async Task<Resultado> EditarOperacion(int actorId, int id, EditarOperacionRequest p)
    {
        var o = await db.OperacionesCaja.FindAsync(id);
        if (o is null) return new Resultado(404, new { mensaje = "La operación no existe" });
        if (p.CashOperationGroupId != o.CashOperationGroupId)
        {
            var g = await db.GruposOperacionCaja.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.CashOperationGroupId);
            if (g is null) return new Resultado(400, new { mensaje = "El grupo elegido no existe" });
            if (!g.IsActive) return GrupoInactivo(g);
            // Ingreso o egreso sale del grupo: con movimientos de caja, la operación no pasa a un grupo de otro tipo.
            var actual = await db.GruposOperacionCaja.AsNoTracking().FirstAsync(x => x.Id == o.CashOperationGroupId);
            if (actual.IsIncome != g.IsIncome && await db.MovimientosCaja.AnyAsync(m => m.CashOperationId == id))
                return new Resultado(409, new { mensaje = $"La operación {o.Name} tiene movimientos de caja: no se puede mover a un grupo de {(g.IsIncome ? "ingresos" : "egresos")}" });
        }

        var nombre = p.Name!.Trim();
        if (await db.OperacionesCaja.AnyAsync(x => x.Id != id && x.Name.ToLower() == nombre.ToLower())) return NombreRepetido("una operación", nombre);
        var cambios = new Cambios();
        cambios.Anotar("cash_operation_group_id", o.CashOperationGroupId, p.CashOperationGroupId, v => o.CashOperationGroupId = v);
        cambios.Anotar("name", o.Name, nombre, v => o.Name = v);
        cambios.Anotar("is_cash", o.IsCash, p.IsCash!.Value, v => o.IsCash = v);
        var accion = cambios.Anotar("is_active", o.IsActive, p.IsActive!.Value, v => o.IsActive = v);
        try { return await GuardarCambios(actorId, "cash_operations", o.Id, cambios, accion, $"la operación {o.Name}"); }
        catch (DbUpdateException ex) when (EsDuplicado(ex)) { return NombreRepetido("una operación", nombre); }
    }

    /// <summary>Decisión 5.5 (Ramiro, 13/12): los nombres de grupos, operaciones y cuentas son únicos sin distinguir mayúsculas.
    /// La base lo garantiza con un índice único sobre lower(name); acá se avisa antes con un mensaje claro.</summary>
    private static Resultado NombreRepetido(string que, string nombre) => new(409, new { mensaje = $"Ya existe {que} con el nombre {nombre}" });

    private static bool EsDuplicado(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static Resultado GrupoInactivo(GrupoOperacionCaja g) =>
        new(409, new { mensaje = $"El grupo {g.Name} está inactivo: no se ofrece para operaciones" });

    // ---------------- Monedas (HU17b)

    public async Task<object> Monedas() =>
        await db.Monedas.AsNoTracking().OrderBy(m => m.Code).Select(m => new { m.Id, m.Code, m.Name }).ToListAsync();

    public async Task<Resultado> CrearMoneda(int actorId, MonedaRequest p)
    {
        var m = new Moneda { Code = p.Code!.Trim().ToUpperInvariant(), Name = p.Name!.Trim() };
        if (await db.Monedas.AnyAsync(x => x.Code.ToUpper() == m.Code)) return MonedaRepetida(m.Code);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.Monedas.Add(m);
            await db.SaveChangesAsync();
            await Auditar(actorId, "crear", "currencies", m.Id, new { code = m.Code, name = m.Name });
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Doble clic o pedidos simultáneos: la restricción UNIQUE de la base rechazó el duplicado.
            return MonedaRepetida(m.Code);
        }
        return new Resultado(201, new { id = m.Id, mensaje = $"Se agregó la moneda {m.Code}" });
    }

    public async Task<Resultado> EditarMoneda(int actorId, int id, MonedaRequest p)
    {
        var m = await db.Monedas.FindAsync(id);
        if (m is null) return new Resultado(404, new { mensaje = "La moneda no existe" });
        var codigo = p.Code!.Trim().ToUpperInvariant();
        if (await db.Monedas.AnyAsync(x => x.Id != id && x.Code.ToUpper() == codigo)) return MonedaRepetida(codigo);
        // Decisión 5.6 (Ramiro, 13/12): el código de una moneda en uso no se puede cambiar (el nombre sí).
        if (codigo != m.Code && await MovimientosQueUsan("currency_id", id) > 0)
            return new Resultado(409, new { mensaje = $"La moneda {m.Code} está en uso (tiene movimientos de caja): no se puede cambiar su código" });

        var cambios = new Cambios();
        cambios.Anotar("code", m.Code, codigo, v => m.Code = v);
        cambios.Anotar("name", m.Name, p.Name!.Trim(), v => m.Name = v);
        try
        {
            return await GuardarCambios(actorId, "currencies", m.Id, cambios, "modificar", $"la moneda {m.Code}");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return MonedaRepetida(codigo);
        }
    }

    private static Resultado MonedaRepetida(string codigo) => new(409, new { mensaje = $"La moneda {codigo} ya existe" });

    // ---------------- Cuentas bancarias (HU17b)

    public Task<ListaPaginada<object>> ListaCuentas(int pagina, int tamano) =>
        Paginacion.Paginar(db.CuentasBancarias.AsNoTracking().OrderBy(c => c.Name).ThenBy(c => c.Id),
            c => (object)new { c.Id, c.Name, c.IsActive }, pagina, tamano);

    public async Task<object> CuentasBancarias(bool soloDisponibles) =>
        await db.CuentasBancarias.AsNoTracking()
            .Where(c => !soloDisponibles || c.IsActive)
            .OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.Name, c.IsActive })
            .ToListAsync();

    public async Task<Resultado> CrearCuentaBancaria(int actorId, CrearCuentaBancariaRequest p)
    {
        var c = new CuentaBancaria { Name = p.Name!.Trim(), IsActive = true };
        if (await db.CuentasBancarias.AnyAsync(x => x.Name.ToLower() == c.Name.ToLower())) return NombreRepetido("una cuenta bancaria", c.Name);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.CuentasBancarias.Add(c);
            await db.SaveChangesAsync();
            await Auditar(actorId, "crear", "bank_accounts", c.Id, new { name = c.Name, is_active = true });
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex) when (EsDuplicado(ex)) { return NombreRepetido("una cuenta bancaria", c.Name); }
        return new Resultado(201, new { id = c.Id, mensaje = $"Se agregó la cuenta bancaria {c.Name}" });
    }

    public async Task<Resultado> EditarCuentaBancaria(int actorId, int id, EditarCuentaBancariaRequest p)
    {
        var c = await db.CuentasBancarias.FindAsync(id);
        if (c is null) return new Resultado(404, new { mensaje = "La cuenta bancaria no existe" });
        var nombre = p.Name!.Trim();
        if (await db.CuentasBancarias.AnyAsync(x => x.Id != id && x.Name.ToLower() == nombre.ToLower())) return NombreRepetido("una cuenta bancaria", nombre);
        var cambios = new Cambios();
        cambios.Anotar("name", c.Name, nombre, v => c.Name = v);
        var accion = cambios.Anotar("is_active", c.IsActive, p.IsActive!.Value, v => c.IsActive = v);
        try { return await GuardarCambios(actorId, "bank_accounts", c.Id, cambios, accion, $"la cuenta bancaria {c.Name}"); }
        catch (DbUpdateException ex) when (EsDuplicado(ex)) { return NombreRepetido("una cuenta bancaria", nombre); }
    }

    // ---------------- Comunes

    /// <summary>Cuenta los movimientos de caja que usan el registro. Consulta directa: cash_movements es de HU04 y esta
    /// historia no le agrega una entidad propia.</summary>
    private Task<int> MovimientosQueUsan(string columna, int id) => columna switch
    {
        "currency_id" => db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM cash_movements WHERE currency_id = {id}").SingleAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(columna))
    };

    /// <summary>Guarda los cambios y su fila de audit_log (valor anterior y nuevo) en una sola transacción.</summary>
    private async Task<Resultado> GuardarCambios(int actorId, string tabla, int id, Cambios cambios, string accion, string que)
    {
        if (cambios.Ninguno) return new Resultado(200, new { mensaje = $"No hubo cambios en {que}" });
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.SaveChangesAsync();
        await Auditar(actorId, accion, tabla, id, new { antes = cambios.Antes, despues = cambios.Despues });
        await tx.CommitAsync();
        var verbo = accion switch { "inactivar" => "inactivó", "activar" => "activó", _ => "modificó" };
        return new Resultado(200, new { mensaje = $"Se {verbo} {que}" });
    }

    private async Task Auditar(int userId, string accion, string tabla, int registro, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = tabla, RecordId = registro,
            Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Valores anterior y nuevo de los campos que cambian, para el detalle de audit_log.</summary>
    private sealed class Cambios
    {
        public Dictionary<string, object?> Antes { get; } = new();
        public Dictionary<string, object?> Despues { get; } = new();
        public bool Ninguno => Antes.Count == 0;
        private bool _inactiva, _activa;

        /// <summary>Aplica el valor si cambió. Devuelve la acción de auditoría según cómo quedó is_active.</summary>
        public string Anotar<T>(string campo, T antes, T despues, Action<T> aplicar)
        {
            if (!EqualityComparer<T>.Default.Equals(antes, despues))
            {
                Antes[campo] = antes;
                Despues[campo] = despues;
                aplicar(despues);
                if (campo == "is_active" && despues is bool activo) { _inactiva = !activo; _activa = activo; }
            }
            return _inactiva ? "inactivar" : _activa ? "activar" : "modificar";
        }
    }
}
