using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Rupi.Api.Datos;

namespace Rupi.Api.Seguridad;

/// <summary>JWT propio de ASP.NET Core (sin servicios externos). Dura 60 minutos, sin renovación en la v1 (spec E1; configurable con Jwt:Minutos).</summary>
public class TokenService(IConfiguration config)
{
    public static SymmetricSecurityKey Clave(IConfiguration config)
    {
        var k = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(k) || k.Length < 32)
            throw new InvalidOperationException("Falta Jwt:Key (variable de entorno Jwt__Key, mínimo 32 caracteres).");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(k));
    }

    public string Crear(Usuario u)
    {
        var minutos = int.TryParse(config["Jwt:Minutos"], out var m) ? m : 60;
        var token = new JwtSecurityToken(
            claims: [new Claim("sub", u.Id.ToString()), new Claim("name", u.UserName), new Claim("jti", Guid.NewGuid().ToString())],
            expires: DateTime.UtcNow.AddMinutes(minutos),
            signingCredentials: new SigningCredentials(Clave(config), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
