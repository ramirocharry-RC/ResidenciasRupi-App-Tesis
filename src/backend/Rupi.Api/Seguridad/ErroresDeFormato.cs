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
    public const string MensajeCaracterNulo = "El pedido tiene caracteres no permitidos";
    /// <summary>Texto con el que <see cref="TextoSinNuloConverter"/> marca su excepción, para reconocerla acá.</summary>
    public const string MarcaCaracterNulo = "caracter_nulo_en_texto";

    public static IActionResult Respuesta(ActionContext contexto)
    {
        // El nombre del parámetro del cuerpo (por ejemplo "pedido") no es un campo de la pantalla: su error
        // ("field is required") acompaña al JSON roto o al cuerpo vacío y ya lo cubre el mensaje general.
        var parametrosDelCuerpo = contexto.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var errores = new List<object>();
        // Un texto con U+0000 (no se puede guardar en la base): mismo 400 para todo el sistema, con el campo que lo traía.
        var nulos = contexto.ModelState.Where(e => e.Value!.Errors.Any(x => TraeCaracterNulo(x))).Select(e => Campo(e.Key)).Where(c => c.Length > 0).ToList();
        if (contexto.ModelState.Any(e => e.Value!.Errors.Any(x => TraeCaracterNulo(x))))
            return new BadRequestObjectResult(new { mensaje = MensajeCaracterNulo, errores = nulos.Select(c => new { campo = c, mensaje = MensajeCaracterNulo }) });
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

    private static bool TraeCaracterNulo(ModelError error)
    {
        if (error.ErrorMessage.Contains(MarcaCaracterNulo)) return true;
        for (var e = error.Exception; e is not null; e = e.InnerException) if (e.Message.Contains(MarcaCaracterNulo)) return true;
        return false;
    }

    /// <summary>"$.items[0].Fecha" o "Items[0].Fecha" → "items[0].fecha": sin el prefijo "$" y en camelCase.</summary>
    private static string Campo(string clave)
    {
        var limpia = clave.TrimStart('$').TrimStart('.');
        limpia = new string(limpia.Where(c => !char.IsControl(c)).Take(100).ToArray());
        return string.Join('.', limpia.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }
}
