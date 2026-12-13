using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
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
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new() { Title = "Residencias Rupi API", Version = "v1" }));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        IssuerSigningKey = TokenService.Clave(builder.Configuration),
        ValidateIssuer = false, ValidateAudience = false, ValidateLifetime = true
    };
});

// Detrás del proxy del hosting (Rupi__ConfiarEnProxy=true) la IP real viene en X-Forwarded-For; sin esto
// todos los visitantes compartirían la IP del proxy y los límites por IP bloquearían a todos juntos.
var confiarEnProxy = builder.Configuration.GetValue<bool>("Rupi:ConfiarEnProxy");
if (confiarEnProxy)
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });

// Límites de peticiones (Estimado, se ajustan con la prueba de carga): global por IP y, además, 5 intentos de login por minuto.
var limiteGlobal = builder.Configuration.GetValue<int?>("Rupi:LimiteGlobalPorMinuto") ?? 120;
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limiteGlobal, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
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
if (confiarEnProxy) app.UseForwardedHeaders();

// Encabezados de seguridad en TODA respuesta (también errores y 404): hallazgos de OWASP ZAP y buenas prácticas OWASP.
// Es una API JSON: no necesita cargar nada de otros orígenes ni mostrarse dentro de un marco.
app.Use(async (ctx, next) =>
{
    ctx.Response.OnStarting(() =>
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["Cross-Origin-Resource-Policy"] = "same-origin";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";
        h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        h["Cache-Control"] = "no-store"; // respuestas con datos de personas: nada en caché del navegador ni de intermediarios
        return Task.CompletedTask;
    });
    await next();
});

// Manejador global: nunca se ve un error técnico. El detalle va al registro con un código que el usuario puede informar.
app.UseExceptionHandler(manejador => manejador.Run(async ctx =>
{
    var codigo = Guid.NewGuid().ToString("N")[..8];
    var error = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Rupi.Errores")
        .LogError(error, "Error inesperado {Codigo} en {Metodo} {Ruta}", codigo, ctx.Request.Method, ctx.Request.Path);
    ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await ctx.Response.WriteAsJsonAsync(new { mensaje = "Ocurrió un error inesperado. Probá de nuevo en unos minutos", codigo });
}));
app.UseRateLimiter();
// Contrato OpenAPI para pruebas automáticas (Schemathesis, OWASP ZAP). Solo fuera de producción.
if (!app.Environment.IsProduction()) app.UseSwagger(o => o.RouteTemplate = "openapi/{documentName}.json");
app.UseAuthentication();
app.MapControllers();
app.Run();

// Necesario para las pruebas de integración (WebApplicationFactory<Program>).
public partial class Program { }
