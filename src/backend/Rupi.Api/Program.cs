using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Rupi.Api.Controllers;
using Rupi.Api.Datos;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

var builder = WebApplication.CreateBuilder(args);

// La conexión y la clave del token salen de variables de entorno (ConnectionStrings__Rupi, Jwt__Key): nunca del repositorio.
builder.Services.AddDbContext<RupiDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Rupi")).UseSnakeCaseNamingConvention());
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<ResidenciaService>();
builder.Services.AddScoped<EmpleadoService>();
builder.Services.AddScoped<ConfiguracionService>();
builder.Services.AddScoped<HistorialService>();
builder.Services.AddScoped<ImpuestoService>();
builder.Services.AddScoped<HabitacionService>();
builder.Services.AddScoped<ResidenteService>();
builder.Services.AddScoped<ReservaService>();
builder.Services.AddScoped<CajaService>();
builder.Services.AddScoped<CuentaCorrienteService>();
builder.Services.AddScoped<AjusteCuentaService>();
builder.Services.AddScoped<DeudaService>();
builder.Services.AddScoped<CuadroMensualService>();
builder.Services.AddScoped<CobranzaService>();
builder.Services.AddScoped<CuotaService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton(ParametrosHash.Opciones());
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddValidatorsFromAssemblyContaining<CrearUsuarioValidator>();
builder.Services.AddHostedService<AdminInicial>();
// Pedidos que no se pueden leer (JSON roto, tipo equivocado, parámetro mal formado): 400 en español con
// `mensaje` y `errores[{campo, mensaje}]`, como el resto del backend, en vez del ProblemDetails automático en inglés.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ErroresDeFormato.Respuesta)
    // Todo texto de todo cuerpo JSON rechaza U+0000 (PostgreSQL no lo guarda).
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new TextoSinNuloConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new() { Title = "Residencias Rupi API", Version = "v1" }));
builder.Services.AddAuthorization();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        IssuerSigningKey = TokenService.Clave(builder.Configuration),
        ValidateIssuer = false, ValidateAudience = false, ValidateLifetime = true
    };
    // Sesión cerrada: si el jti del token está revocado, se rechaza aunque no haya vencido.
    o.Events = new JwtBearerEvents
    {
        // El token puede venir en la cookie HttpOnly rupi_token (navegador) o en Authorization: Bearer (clientes de API y pruebas).
        OnMessageReceived = ctx =>
        {
            if (!string.IsNullOrEmpty(ctx.Request.Headers.Authorization)) return Task.CompletedTask;
            if (!ctx.Request.Cookies.TryGetValue(AuthController.NombreCookie, out var token)) return Task.CompletedTask;
            // Anti-CSRF (defensa en profundidad además de SameSite=Strict): con cookie, todo pedido que modifica
            // exige un encabezado propio, que un formulario de otro sitio no puede enviar.
            var seguro = HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method) || HttpMethods.IsOptions(ctx.Request.Method);
            if (!seguro && ctx.Request.Headers["X-Rupi-Csrf"] != "1") { ctx.NoResult(); return Task.CompletedTask; }
            ctx.Token = token;
            return Task.CompletedTask;
        },
        OnTokenValidated = async ctx =>
        {
            var jti = ctx.Principal?.FindFirst("jti")?.Value;
            var db = ctx.HttpContext.RequestServices.GetRequiredService<RupiDbContext>();
            if (jti is null || await db.TokensRevocados.AnyAsync(t => t.Jti == jti)) ctx.Fail("Sesión cerrada");
        }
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
// Una base que ya existe no corre schema.sql: se la pone al día antes de atender pedidos (falla con un mensaje claro si no puede).
await Migraciones.Aplicar(builder.Configuration.GetConnectionString("Rupi"));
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

// Eventos de seguridad (OWASP ASVS 7.x): 401, 403 y 429 quedan en el registro, sin datos personales ni claves.
var eventos = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Rupi.Seguridad");
app.Use(async (ctx, next) =>
{
    await next();
    if (ctx.Response.StatusCode is 401 or 403 or 429)
        eventos.LogWarning("evento_seguridad estado={Estado} metodo={Metodo} ruta={Ruta} ip={Ip}",
            ctx.Response.StatusCode, ctx.Request.Method, ctx.Request.Path.Value, ctx.Connection.RemoteIpAddress);
});
// PostgreSQL no guarda el carácter nulo (U+0000) en un texto: llegaba a la base y daba 500 (hallazgo del fuzzing con sesión, GET /api/empleados?buscar=%00).
// Una consulta o una ruta que lo traiga se rechaza acá con 400, para todos los endpoints.
app.Use(async (ctx, next) =>
{
    static bool ConNulo(string? t) => t is not null && t.Contains('\0');
    if (ConNulo(ctx.Request.Path.Value) || ctx.Request.Query.Any(q => ConNulo(q.Key) || q.Value.Any(ConNulo)))
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        await ctx.Response.WriteAsJsonAsync(new { mensaje = "La consulta tiene caracteres no permitidos" });
        return;
    }
    await next();
});
app.UseRateLimiter();
// Contrato OpenAPI para pruebas automáticas (Schemathesis, OWASP ZAP). Solo fuera de producción.
if (!app.Environment.IsProduction()) app.UseSwagger(o => o.RouteTemplate = "openapi/{documentName}.json");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

// Necesario para las pruebas de integración (WebApplicationFactory<Program>).
public partial class Program { }
