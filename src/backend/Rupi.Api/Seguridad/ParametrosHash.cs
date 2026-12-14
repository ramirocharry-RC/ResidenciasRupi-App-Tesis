using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Rupi.Api.Seguridad;

/// <summary>PBKDF2-HMAC-SHA512 con 210 000 iteraciones: mínimo de OWASP (Password Storage Cheat Sheet) para ese algoritmo.</summary>
public static class ParametrosHash
{
    public const int Iteraciones = 210_000;
    public static IOptions<PasswordHasherOptions> Opciones() =>
        Options.Create(new PasswordHasherOptions { IterationCount = Iteraciones });
}
