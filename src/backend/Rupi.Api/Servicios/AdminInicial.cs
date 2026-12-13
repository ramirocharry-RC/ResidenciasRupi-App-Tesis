using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// Crea el Administrador inicial si no hay usuarios (CU02 lo exige para crear a los demás).
/// Usuario y contraseña salen de la configuración (Rupi__AdminUser, Rupi__AdminPassword): nunca del repositorio.
/// </summary>
public class AdminInicial(IServiceProvider sp, IConfiguration config) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        var user = config["Rupi:AdminUser"];
        var pass = config["Rupi:AdminPassword"];
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass)) return;

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RupiDbContext>();
        if (await db.Usuarios.AnyAsync(ct)) return;
        await scope.ServiceProvider.GetRequiredService<UsuarioService>().Crear(0, user, pass, esAdmin: true);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
