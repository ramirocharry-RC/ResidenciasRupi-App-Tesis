using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// HU06b Alta de residente con cama. Reglas: queda activo con una asignación vigente (end_date nulo) desde la fecha de
/// ingreso; una cama ocupada no se asigna a otro residente ("Esa cama está ocupada", decisión de Ramiro 13/12); la cama
/// debe estar activa y su residencia también (HU14, decisión de concurrencia). El residente nunca se borra (RNF03).
/// El alta, la asignación y su fila de audit_log van en una sola transacción.
/// </summary>
public class ResidenteService(RupiDbContext db)
{
    public const string CamaOcupada = HabitacionService.CamaOcupada;

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    /// <summary>HU06c: lista paginada con búsqueda por nombre, apellido o documento (con o sin puntos) y su cama vigente.</summary>
    public Task<ListaPaginada<ResidenteFila>> Listar(int pagina, int tamano, string? buscar)
    {
        IQueryable<Residente> q = db.Residentes.AsNoTracking();
        var patron = Paginacion.Patron(buscar);
        if (patron is not null)
        {
            // La coincidencia por dígitos (documento con o sin puntos) solo vale si el texto es numérico (con . - o espacios):
            // "UiSin2" no es un documento y no puede traer residentes por el 2.
            var texto = (buscar ?? "").Trim();
            var esNumerico = texto.Length > 0 && texto.All(c => char.IsAsciiDigit(c) || c is '.' or '-' or ' ');
            var digitos = esNumerico ? new string(texto.Where(char.IsAsciiDigit).ToArray()) : "";
            var patronDigitos = digitos.Length > 0 ? "%" + digitos + "%" : null;
            q = q.Where(r => EF.Functions.ILike(EF.Functions.Unaccent(r.FirstName), EF.Functions.Unaccent(patron), "\\") || EF.Functions.ILike(EF.Functions.Unaccent(r.LastName), EF.Functions.Unaccent(patron), "\\")
                || EF.Functions.ILike(EF.Functions.Unaccent(r.FirstName + " " + r.LastName), EF.Functions.Unaccent(patron), "\\") || EF.Functions.ILike(EF.Functions.Unaccent(r.LastName + " " + r.FirstName), EF.Functions.Unaccent(patron), "\\")
                || (r.DocumentNumber != null && (EF.Functions.ILike(EF.Functions.Unaccent(r.DocumentNumber), EF.Functions.Unaccent(patron), "\\")
                    || (patronDigitos != null && EF.Functions.ILike(EF.Functions.Unaccent(r.DocumentNumber.Replace(".", "").Replace("-", "").Replace(" ", "")), patronDigitos, "\\")))));
        }
        var filas = from r in q
                    from a in db.AsignacionesDeCama.Where(x => x.ResidentId == r.Id && x.EndDate == null).DefaultIfEmpty()
                    from c in db.Camas.Where(x => a != null && x.Id == a.BedId).DefaultIfEmpty()
                    from h in db.Habitaciones.Where(x => c != null && x.Id == c.RoomId).DefaultIfEmpty()
                    from u in db.Unidades.Where(x => h != null && x.Id == h.BusinessUnitId).DefaultIfEmpty()
                    orderby r.LastName, r.FirstName, r.Id
                    select new ResidenteFila(r.Id, r.FirstName, r.LastName, r.DocumentNumber, r.Phone, r.IsActive,
                        u == null ? null : u.Name, h == null ? null : h.Number, c == null ? null : c.Number);
        return Paginacion.Paginar((IOrderedQueryable<ResidenteFila>)filas, f => f, pagina, tamano);
    }

    /// <summary>HU06d: ficha del residente con su cama vigente (null si no tiene).</summary>
    public async Task<Resultado> Obtener(int id)
    {
        var r = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var cama = await (from a in db.AsignacionesDeCama.AsNoTracking() where a.ResidentId == id && a.EndDate == null
                          join c in db.Camas.AsNoTracking() on a.BedId equals c.Id
                          join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id
                          join u in db.Unidades.AsNoTracking() on h.BusinessUnitId equals u.Id
                          select new { bedId = c.Id, bedNumber = c.Number, roomId = h.Id, roomNumber = h.Number, unitId = u.Id, unitName = u.Name, startDate = a.StartDate })
                         .FirstOrDefaultAsync();
        return new Resultado(200, new
        {
            id = r.Id, firstName = r.FirstName, lastName = r.LastName, documentNumber = r.DocumentNumber, phone = r.Phone, email = r.Email,
            monthlyFeeAmount = r.MonthlyFeeAmount, isActive = r.IsActive, bed = cama
        });
    }

    private static object Ficha(Residente r) => new
    {
        first_name = r.FirstName, last_name = r.LastName, document_number = r.DocumentNumber, phone = r.Phone, email = r.Email,
        monthly_fee_amount = r.MonthlyFeeAmount
    };

    /// <summary>HU06d CA1 y CA4: modifica la ficha de un residente activo. Sin cambios no escribe audit_log. Una transacción con la fila bloqueada.</summary>
    public async Task<Resultado> Modificar(int actorId, int id, ModificarResidenteRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM residents WHERE id = {id} FOR UPDATE");
        var r = await db.Residentes.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        if (!r.IsActive) return new Resultado(409, new { mensaje = $"{r.FirstName} {r.LastName} está dado de baja: no se puede modificar su ficha" });
        var documento = Limpio(p.DocumentNumber);
        if (documento != r.DocumentNumber && await DocumentoRepetido(documento, id) is { } repetido) return repetido;
        var antes = Ficha(r);
        var cuotaAntes = r.MonthlyFeeAmount;
        var tupla = (r.FirstName, r.LastName, r.DocumentNumber, r.Phone, r.Email);
        r.FirstName = p.FirstName!.Trim(); r.LastName = p.LastName!.Trim(); r.DocumentNumber = Limpio(p.DocumentNumber);
        r.Phone = Limpio(p.Phone); r.Email = Limpio(p.Email); r.MonthlyFeeAmount = p.MonthlyFeeAmount!.Value;
        var despues = Ficha(r);
        var nombre = $"{r.FirstName} {r.LastName}";
        // Se compara el valor (1000 y 1000,00 son lo mismo), no el texto.
        if (tupla == (r.FirstName, r.LastName, r.DocumentNumber, r.Phone, r.Email) && cuotaAntes == r.MonthlyFeeAmount)
            return new Resultado(200, new { id, mensaje = $"La ficha de {nombre} quedó sin cambios" });
        await db.SaveChangesAsync();
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "modificar", TableName = "residents", RecordId = id,
            Detail = JsonSerializer.Serialize(new { antes, despues })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(200, new { id, mensaje = $"Se modificó la ficha de {nombre}" });
    }

    /// <summary>HU06d CA2, CA3, CA4 y CA5: cambia de cama a un residente activo. Cierra la asignación vigente (end_date = fecha del cambio) y abre
    /// otra; conserva el historial. Mismo orden de bloqueos que el alta (residente, residencia, cama): dos cambios a la misma cama libre no se pisan.</summary>
    public async Task<Resultado> CambiarCama(int actorId, int id, CambiarCamaRequest p)
    {
        var camaId = p.BedId!.Value;
        var fecha = p.StartDate!.Value;
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM residents WHERE id = {id} FOR UPDATE");
        var r = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var nombre = $"{r.FirstName} {r.LastName}";
        if (!r.IsActive) return new Resultado(409, new { mensaje = $"{nombre} está dado de baja: no se puede cambiar de cama" });

        var unidadId = await db.Camas.AsNoTracking().Where(c => c.Id == camaId).Select(c => (int?)c.Habitacion!.BusinessUnitId).FirstOrDefaultAsync();
        if (unidadId is null) return new Resultado(404, new { mensaje = "La cama no existe" });
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {unidadId} FOR SHARE");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM beds WHERE id = {camaId} FOR UPDATE");

        var cama = await db.Camas.Include(c => c.Habitacion).FirstAsync(c => c.Id == camaId);
        var habitacion = cama.Habitacion!;
        var unidad = await db.Unidades.AsNoTracking().FirstAsync(u => u.Id == habitacion.BusinessUnitId);
        var vigente = await db.AsignacionesDeCama.FirstOrDefaultAsync(a => a.ResidentId == id && a.EndDate == null);
        if (vigente?.BedId == camaId) return new Resultado(409, new { mensaje = $"{nombre} ya está en esa cama" });
        if (!unidad.IsActive)
            return new Resultado(409, new { mensaje = $"La residencia {unidad.Name} está inactiva: elegí una cama de una residencia activa" });
        if (!cama.IsActive)
            return new Resultado(409, new { mensaje = $"La cama {cama.Number} de la habitación {habitacion.Number} está deshabilitada: elegí otra" });
        if (await db.AsignacionesDeCama.AnyAsync(a => a.BedId == camaId && a.EndDate == null))
            return Ocupada(cama, habitacion);
        if (vigente is not null && fecha < vigente.StartDate)
        {
            var mensaje = $"La fecha del cambio no puede ser anterior al ingreso a la cama actual ({vigente.StartDate:dd/MM/yyyy})";
            return new Resultado(400, new { mensaje, errores = new[] { new { campo = "startDate", mensaje } } });
        }

        object? bedAntes = null;
        if (vigente is not null)
        {
            var camaVieja = await db.Camas.AsNoTracking().Include(c => c.Habitacion).FirstAsync(c => c.Id == vigente.BedId);
            bedAntes = new { bed_id = camaVieja.Id, cama = camaVieja.Number, habitacion = camaVieja.Habitacion!.Number, start_date = vigente.StartDate };
            vigente.EndDate = fecha;
            await db.SaveChangesAsync();
        }
        var nueva = new AsignacionDeCama { ResidentId = id, BedId = camaId, StartDate = fecha };
        db.AsignacionesDeCama.Add(nueva);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Ocupada(cama, habitacion); // garantía final de la base (ux_bed_current_assignment): la transacción se deshace
        }
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "cambiar_cama", TableName = "residents", RecordId = id, BusinessUnitId = unidad.Id,
            Detail = JsonSerializer.Serialize(new
            {
                antes = new { cama = bedAntes },
                despues = new { cama = new { bed_id = camaId, cama = cama.Number, habitacion = habitacion.Number, residencia = unidad.Name, start_date = fecha } }
            })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var mensajeOk = bedAntes is null
            ? $"Se asignó a {nombre} la cama {cama.Number} de la habitación {habitacion.Number} ({unidad.Name})"
            : $"Se cambió a {nombre} de la cama {((dynamic)bedAntes).cama} de la habitación {((dynamic)bedAntes).habitacion} a la cama {cama.Number} de la habitación {habitacion.Number} ({unidad.Name})";
        return new Resultado(200, new { id, mensaje = mensajeOk });
    }

    /// <summary>HU06c: observaciones del residente, la más reciente primero (fecha y después id).</summary>
    public async Task<Resultado> ListarNotas(int residenteId, int pagina, int tamano)
    {
        if (!await db.Residentes.AnyAsync(r => r.Id == residenteId)) return new Resultado(404, new { mensaje = "El residente no existe" });
        var q = db.NotasResidente.AsNoTracking().Where(n => n.ResidentId == residenteId).OrderByDescending(n => n.NoteDate).ThenByDescending(n => n.Id);
        return new Resultado(200, await Paginacion.Paginar(q, n => new NotaFila(n.Id, n.NoteDate, n.Text, n.IsDebtDetail, n.Amount), pagina, tamano));
    }

    /// <summary>HU06c CA2 y CA5: guarda la observación y su fila de audit_log en una sola transacción.</summary>
    public async Task<Resultado> AgregarNota(int actorId, int residenteId, NotaResidenteRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var r = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == residenteId);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var nota = new NotaResidente
        {
            ResidentId = residenteId, NoteDate = p.NoteDate!.Value, Text = p.Text!.Trim(), IsDebtDetail = p.IsDebtDetail,
            Amount = p.IsDebtDetail ? p.Amount : null
        };
        db.NotasResidente.Add(nota);
        await db.SaveChangesAsync();
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "resident_notes", RecordId = nota.Id,
            Detail = JsonSerializer.Serialize(new { antes = (object?)null, despues = new { residentId = residenteId, noteDate = nota.NoteDate, text = nota.Text, isDebtDetail = nota.IsDebtDetail, amount = nota.Amount } })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(201, new { id = nota.Id, mensaje = $"Se registró la observación de {r.FirstName} {r.LastName}" });
    }

    public async Task<Resultado> DarDeAlta(int actorId, AltaResidenteRequest p)
    {
        var camaId = p.BedId!.Value;
        await using var tx = await db.Database.BeginTransactionAsync();

        // La residencia de una cama no cambia (rooms.business_unit_id no se modifica), así que se lee sin bloquear
        // para tomar los bloqueos en el mismo orden que HabitacionService.Modificar (residencia y después cama) y no trabarse.
        var unidadId = await db.Camas.AsNoTracking().Where(c => c.Id == camaId)
            .Select(c => (int?)c.Habitacion!.BusinessUnitId).FirstOrDefaultAsync();
        if (unidadId is null) return new Resultado(404, new { mensaje = "La cama no existe" });

        // FOR SHARE en la residencia: no se inactiva (HU12b) mientras se asigna una de sus camas.
        // FOR UPDATE en la cama: nadie la asigna ni la deshabilita (HU14) hasta que termine esta alta.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {unidadId} FOR SHARE");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM beds WHERE id = {camaId} FOR UPDATE");

        var cama = await db.Camas.Include(c => c.Habitacion).FirstAsync(c => c.Id == camaId);
        var habitacion = cama.Habitacion!;
        var unidad = await db.Unidades.AsNoTracking().FirstAsync(u => u.Id == habitacion.BusinessUnitId);
        if (!unidad.IsActive)
            return new Resultado(409, new { mensaje = $"La residencia {unidad.Name} está inactiva: elegí una cama de una residencia activa" });
        if (!cama.IsActive)
            return new Resultado(409, new { mensaje = $"La cama {cama.Number} de la habitación {habitacion.Number} está deshabilitada: elegí otra" });
        if (await db.AsignacionesDeCama.AnyAsync(a => a.BedId == camaId && a.EndDate == null))
            return Ocupada(cama, habitacion);

        if (await DocumentoRepetido(Limpio(p.DocumentNumber), null) is { } repetido) return repetido;

        var r = new Residente
        {
            FirstName = p.FirstName!.Trim(), LastName = p.LastName!.Trim(), DocumentNumber = Limpio(p.DocumentNumber),
            Phone = Limpio(p.Phone), Email = Limpio(p.Email), MonthlyFeeAmount = p.MonthlyFeeAmount!.Value, IsActive = true
        };
        db.Residentes.Add(r);
        await db.SaveChangesAsync();
        var asignacion = new AsignacionDeCama { ResidentId = r.Id, BedId = camaId, StartDate = p.StartDate!.Value };
        db.AsignacionesDeCama.Add(asignacion);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Garantía final de la base (ux_bed_current_assignment): la transacción se deshace y no queda el residente.
            return Ocupada(cama, habitacion);
        }

        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "residents", RecordId = r.Id,
            BusinessUnitId = unidad.Id,
            Detail = JsonSerializer.Serialize(new
            {
                first_name = r.FirstName, last_name = r.LastName, document_number = r.DocumentNumber, phone = r.Phone,
                email = r.Email, monthly_fee_amount = r.MonthlyFeeAmount, is_active = r.IsActive,
                asignacion = new { id = asignacion.Id, bed_id = camaId, cama = cama.Number, habitacion = habitacion.Number, start_date = asignacion.StartDate }
            })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(201, new
        {
            id = r.Id,
            mensaje = $"Se dio de alta a {r.FirstName} {r.LastName} en la cama {cama.Number} de la habitación {habitacion.Number} ({unidad.Name})"
        });
    }

    /// <summary>Camas para el alta (HU06b CA5): activas, de una residencia activa y sin asignación vigente. Las ocupadas no aparecen.</summary>
    public async Task<Resultado> CamasParaAsignar(int unidadId)
    {
        var unidad = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(u => u.Id == unidadId && u.IsActive);
        if (unidad is null) return new Resultado(404, new { mensaje = "La residencia no existe o está inactiva" });

        var camas = await db.Camas.AsNoTracking()
            .Where(c => c.IsActive && c.Habitacion!.BusinessUnitId == unidadId
                && !db.AsignacionesDeCama.Any(a => a.BedId == c.Id && a.EndDate == null))
            .OrderBy(c => c.Habitacion!.Number).ThenBy(c => c.Id)
            .Select(c => new
            {
                id = c.Id, numero = c.Number, habitacionId = c.RoomId, habitacion = c.Habitacion!.Number,
                tipoHabitacion = c.Habitacion.RoomType, genero = c.Habitacion.Gender
            }).ToListAsync();
        var vacio = camas.Count == 0;
        return new Resultado(200, new
        {
            unidad = new { id = unidad.Id, nombre = unidad.Name },
            vacio,
            mensaje = vacio ? $"La residencia {unidad.Name} no tiene camas libres" : null,
            camas
        });
    }

    /// <summary>HU11: baja del residente. Pasa a inactivo y libera su cama (cierra la asignación vigente con la fecha de hoy); no se borra nada.
    /// Con cuotas pendientes avisa el saldo y pide confirmarlo (409 con requiereConfirmacion); la baja no perdona la deuda.
    /// *Estimado:* el saldo es la suma de las cuotas pendientes (monthly_fees); la cuenta corriente completa es HU07c.</summary>
    public async Task<Resultado> DarDeBaja(int actorId, int id, bool confirmarDeuda)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Se bloquea la fila: dos bajas simultáneas del mismo residente no se pisan (la segunda ve "ya está inactivo").
        await db.Database.ExecuteSqlRawAsync("SELECT id FROM residents WHERE id = {0} FOR UPDATE", id);
        var r = await db.Residentes.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new Resultado(404, new { mensaje = "El residente no existe" });
        var nombre = $"{r.FirstName} {r.LastName}";
        if (!r.IsActive) return new Resultado(409, new { mensaje = $"{nombre} ya está inactivo" });

        // Decisión de Ramiro (14/12): con reservas no se puede dar de baja. Vigente = año de la reserva >= año en curso (las de años pasados son historial).
        // Se evalúa antes que el aviso de deuda y no pide confirmación ni cancela nada.
        var anioActual = ReservaService.Hoy().Year;
        var reserva = await (from rv in db.Reservas.AsNoTracking() where rv.ResidentId == id && rv.ReservationYear >= anioActual
                             join c in db.Camas.AsNoTracking() on rv.BedId equals c.Id
                             orderby rv.ReservationYear, rv.Id select new { rv.ReservationYear, c.Number }).FirstOrDefaultAsync();
        if (reserva is not null)
            return new Resultado(409, new { mensaje = $"{nombre} tiene una reserva vigente de la cama {reserva.Number} para {reserva.ReservationYear}: no se puede dar de baja mientras la tenga" });

        // SQL directo: la entidad de monthly_fees llega con HU07a; esta historia solo necesita la suma de lo pendiente.
        var saldo = await db.Database.SqlQuery<decimal>($"SELECT COALESCE(SUM(amount), 0) AS \"Value\" FROM monthly_fees WHERE resident_id = {id} AND status = 'pendiente'").SingleAsync();
        var pesos = "$ " + saldo.ToString("#,##0.00", new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });
        if (saldo > 0 && !confirmarDeuda)
            return new Resultado(409, new { requiereConfirmacion = true, saldo, mensaje = $"{nombre} tiene un saldo pendiente de {pesos}. La baja no lo perdona: queda en su cuenta. Confirmá para darlo de baja." });

        r.IsActive = false;
        var vigente = await db.AsignacionesDeCama.FirstOrDefaultAsync(a => a.ResidentId == id && a.EndDate == null);
        int? unidad = null;
        if (vigente is not null)
        {
            // La base exige fin >= inicio (ck_assignment_dates): si la asignación empieza en el futuro, termina el mismo día que empieza.
            vigente.EndDate = ReservaService.Hoy() < vigente.StartDate ? vigente.StartDate : ReservaService.Hoy();
            unidad = await (from c in db.Camas.AsNoTracking() where c.Id == vigente.BedId
                            join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id select (int?)h.BusinessUnitId).FirstOrDefaultAsync();
        }
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "inactivar", TableName = "residents", RecordId = id, BusinessUnitId = unidad,
            // Convención de HU19: {"antes": ..., "despues": ...}, más el saldo y la cama liberada.
            Detail = JsonSerializer.Serialize(new { antes = new { is_active = true }, despues = new { is_active = false }, saldo, cama = vigente?.BedId })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var libera = vigente is not null ? " y se liberó su cama" : "";
        return new Resultado(200, new { id, saldo, mensaje = $"Se dio de baja a {nombre}{libera}" + (saldo > 0 ? $"; su saldo de {pesos} sigue pendiente" : "") });
    }

    private static Resultado Ocupada(Cama c, Habitacion h) =>
        new(409, new { mensaje = $"{CamaOcupada} ({c.Number} de la habitación {h.Number}): elegí otra" });

    /// <summary>DNI único (Ramiro 15/12, igual que empleados): compara el documento sin puntos, guiones ni espacios y sin distinguir mayúsculas,
    /// contra todos los residentes (también los dados de baja). Toma un bloqueo por documento: dos altas simultáneas no se pisan. Sin documento no hay repetido.</summary>
    private async Task<Resultado?> DocumentoRepetido(string? documento, int? exceptoId)
    {
        if (documento is null) return null;
        var clave = System.Text.RegularExpressions.Regex.Replace(documento, @"[.\-\s]", "").ToUpperInvariant();
        if (clave.Length == 0) return null;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"residents.document_number:" + clave}))");
        var otro = (await db.Database.SqlQuery<OtroResidente>($@"SELECT first_name AS ""Nombre"", last_name AS ""Apellido"", is_active AS ""Activo""
            FROM residents WHERE document_number IS NOT NULL AND id <> {exceptoId ?? 0}
              AND upper(regexp_replace(document_number, '[.\-\s]', '', 'g')) = {clave} ORDER BY id LIMIT 1").ToListAsync()).FirstOrDefault();
        if (otro is null) return null;
        var mensaje = $"Ya existe un residente con ese DNI ({otro.Nombre} {otro.Apellido}{(otro.Activo ? "" : ", dado de baja")})";
        return new Resultado(409, new { mensaje, errores = new[] { new { campo = "documentNumber", mensaje } } });
    }

    private sealed record OtroResidente(string Nombre, string Apellido, bool Activo);

    private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

public record NotaFila(int Id, DateOnly NoteDate, string Text, bool IsDebtDetail, decimal? Amount);

public record ResidenteFila(int Id, string FirstName, string LastName, string? DocumentNumber, string? Phone, bool IsActive,
    string? UnitName, string? RoomNumber, string? BedNumber);
