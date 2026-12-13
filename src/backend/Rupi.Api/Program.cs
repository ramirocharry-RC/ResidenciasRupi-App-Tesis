using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Rupi.Api.Datos;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

var builder = WebApplication.CreateBuilder(args);

// La conexión y la clave del token salen de variables de entorno (ConnectionStrings__Rupi, Jwt__Key): nunca del repositorio.
builder.Services.AddDbContext<RupiDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Rupi")).UseSnakeCaseNamingConvention());
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddValidatorsFromAssemblyContaining<CrearUsuarioValidator>();
builder.Services.AddHostedService<AdminInicial>();
builder.Services.AddControllers();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        IssuerSigningKey = TokenService.Clave(builder.Configuration),
        ValidateIssuer = false, ValidateAudience = false, ValidateLifetime = true
    };
});

var app = builder.Build();
app.UseAuthentication();
app.MapControllers();
app.Run();

// Necesario para las pruebas de integración (WebApplicationFactory<Program>).
public partial class Program { }
