using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Rupi.Api.Datos;

namespace Rupi.Api.Seguridad;

/// <summary>JWT propio de ASP.NET Core (sin servicios externos). Duración configurable; 8 h es Estimado.</summary>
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
        var horas = int.TryParse(config["Jwt:Horas"], out var h) ? h : 8;
        var token = new JwtSecurityToken(
            claims: [new Claim("sub", u.Id.ToString()), new Claim("name", u.UserName)],
            expires: DateTime.UtcNow.AddHours(horas),
            signingCredentials: new SigningCredentials(Clave(config), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
