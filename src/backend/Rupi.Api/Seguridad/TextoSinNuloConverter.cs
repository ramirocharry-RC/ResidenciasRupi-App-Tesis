using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rupi.Api.Seguridad;

/// <summary>PostgreSQL no guarda el carácter nulo (U+0000) en un texto: un «Ana\u0000» del cuerpo JSON llegaba a la base y daba 500. Este conversor se aplica a todo
/// texto de todo cuerpo JSON (actual o futuro) y lo rechaza al leerlo; <see cref="ErroresDeFormato"/> lo responde con 400 y el formato de error de siempre.</summary>
public sealed class TextoSinNuloConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type tipo, JsonSerializerOptions opciones)
    {
        var texto = reader.GetString();
        if (texto is not null && texto.Contains('\0')) throw new JsonException(ErroresDeFormato.MarcaCaracterNulo);
        return texto;
    }

    public override void Write(Utf8JsonWriter writer, string valor, JsonSerializerOptions opciones) => writer.WriteStringValue(valor);
}
