namespace Rupi.Api.Datos;

/// <summary>Habitación de una residencia (tabla rooms).</summary>
public class Habitacion
{
    public int Id { get; set; }
    public int BusinessUnitId { get; set; }
    public string Number { get; set; } = "";
    public string RoomType { get; set; } = "";
    public string? Gender { get; set; }
    public List<Cama> Camas { get; set; } = [];
}

/// <summary>Cama de una habitación (tabla beds). No se borra: se deshabilita (is_active = false) y conserva su historial.</summary>
public class Cama
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public string Number { get; set; } = "";
    public bool IsActive { get; set; }
    public Habitacion? Habitacion { get; set; }
}

/// <summary>Asignación de cama a un residente (tabla bed_assignments). HU14 la lee; HU06b la crea en el alta. Vigente si end_date es nulo.</summary>
public class AsignacionDeCama
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public int BedId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}
