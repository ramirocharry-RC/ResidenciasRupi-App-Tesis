using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Rupi.Api.Seguridad;

/// <summary>
/// 400 cuando el pedido no se puede leer (JSON roto, tipo equivocado, fecha inválida, parámetro de consulta mal formado):
/// mismo formato que el resto del backend (`mensaje` para el cartel y `errores[{campo, mensaje}]`), en español.
/// Nunca se devuelve el texto original de ASP.NET Core ni de System.Text.Json (inglés, tipos .NET, posiciones).
/// </summary>
public static class ErroresDeFormato
{
    public const string Mensaje = "El formato del pedido no es válido";

    public static IActionResult Respuesta(ActionContext contexto)
    {
        // El nombre del parámetro del cuerpo (por ejemplo "pedido") no es un campo de la pantalla: su error
        // ("field is required") acompaña al JSON roto o al cuerpo vacío y ya lo cubre el mensaje general.
        var parametrosDelCuerpo = contexto.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var errores = new List<object>();
        foreach (var (clave, entrada) in contexto.ModelState)
        {
            if (entrada.Errors.Count == 0 || parametrosDelCuerpo.Contains(clave)) continue;
            var campo = Campo(clave);
            if (campo.Length == 0) continue; // error de todo el cuerpo (sintaxis): solo el mensaje general
            // Sin valor recibido y fuera del JSON leído: falta un campo obligatorio. Lo demás es formato.
            var falta = !clave.StartsWith('$') && entrada.RawValue is null && entrada.AttemptedValue is null;
            errores.Add(new
            {
                campo,
                mensaje = falta ? $"Falta el valor de {campo}" : $"El valor de {campo} no tiene el formato esperado"
            });
        }
        return new BadRequestObjectResult(new { mensaje = Mensaje, errores });
    }

    /// <summary>"$.items[0].Fecha" o "Items[0].Fecha" → "items[0].fecha": sin el prefijo "$" y en camelCase.</summary>
    private static string Campo(string clave)
    {
        var limpia = clave.TrimStart('$').TrimStart('.');
        limpia = new string(limpia.Where(c => !char.IsControl(c)).Take(100).ToArray());
        return string.Join('.', limpia.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }
}
