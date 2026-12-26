using Api.Data;
using Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

/// <summary>
/// Deja la base lista al arrancar la API: aplica las migraciones pendientes y asegura
/// que existan los roles base de ASP.NET Core Identity.
/// </summary>
public class InitData(IServiceProvider serviceProvider) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var servicios = scope.ServiceProvider;

        var context = servicios.GetRequiredService<AppDbContext>();

        // Plazo ampliado solo para este contexto de arranque, así una migración grande no se corta.
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        await context.Database.MigrateAsync(cancellationToken);

        var roleManager = servicios.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        if (!await roleManager.RoleExistsAsync(Roles.Estudiante))
        {
            var resultado = await roleManager.CreateAsync(new IdentityRole<Guid>(Roles.Estudiante));
            if (!resultado.Succeeded)
            {
                var errores = string.Join("; ", resultado.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"No se pudo crear el rol '{Roles.Estudiante}': {errores}");
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
