using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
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

// Límite de intentos de inicio de sesión: 5 por minuto por IP, luego 429 (spec E1; sin bloqueo de cuenta).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { mensaje = "Demasiados intentos. Esperá un minuto y probá de nuevo" }, ct);
    };
});

var app = builder.Build();
app.UseRateLimiter();
app.UseAuthentication();
app.MapControllers();
app.Run();

// Necesario para las pruebas de integración (WebApplicationFactory<Program>).
public partial class Program { }
