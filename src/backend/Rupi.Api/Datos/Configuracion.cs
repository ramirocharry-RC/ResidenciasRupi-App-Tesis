namespace Rupi.Api.Datos;

// Catálogos de Configuración (HU17a, HU17b). Tablas y columnas como en src/db/schema.sql.

/// <summary>cash_operation_groups: grupo que clasifica las operaciones de caja.</summary>
public class GrupoOperacionCaja
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsHeader { get; set; }
    public bool IsActive { get; set; }
    public bool IsIncome { get; set; }
}

/// <summary>cash_operations: operación de caja, siempre dentro de un grupo.</summary>
public class OperacionCaja
{
    public int Id { get; set; }
    public int CashOperationGroupId { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
    public bool IsCash { get; set; }
}

/// <summary>currencies: moneda, con código único de 3 letras.</summary>
public class Moneda
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

/// <summary>bank_accounts: cuenta bancaria, con estado (activa o inactiva).</summary>
public class CuentaBancaria
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
}
