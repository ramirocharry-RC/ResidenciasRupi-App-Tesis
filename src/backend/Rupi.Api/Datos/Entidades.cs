namespace Rupi.Api.Datos;

public class Usuario
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; }
}

public class PermisoModulo
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string ModuleCode { get; set; } = "";
    public bool CanView { get; set; }
    public bool CanModify { get; set; }
}

public class RegistroAuditoria
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime ActionAt { get; set; }
    public string Action { get; set; } = "";
    public string TableName { get; set; } = "";
    public int RecordId { get; set; }
    public int? BusinessUnitId { get; set; }
    public string? Detail { get; set; }
}

public class TokenRevocado
{
    public string Jti { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
}
