using Rupi.Api.Datos;

namespace Rupi.Api.Seguridad;

/// <summary>Permite el acceso si el usuario tiene el permiso pedido en alguno de los módulos indicados (RNF02).
/// Los catálogos de caja los mantiene Configuración, pero quien registra caja también tiene que poder leerlos.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequiereAlgunModuloAttribute(Permiso permiso, params string[] modulos) : FiltroDeAcceso
{
    protected override bool Permite(Usuario usuario, List<PermisoModulo> permisos) =>
        permisos.Any(p => modulos.Contains(p.ModuleCode) && (permiso == Permiso.Ver ? p.CanView || p.CanModify : p.CanModify));
}

/// <summary>Cualquier usuario con sesión válida y activo (por ejemplo, para armar su propio menú).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class UsuarioActivoAttribute : FiltroDeAcceso
{
    protected override bool Permite(Usuario usuario, List<PermisoModulo> permisos) => true;
}
