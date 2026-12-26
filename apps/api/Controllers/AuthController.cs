using System.Security.Claims;
using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<Usuario> userManager,
    SignInManager<Usuario> signInManager,
    AppDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// Inicia el flujo de autenticación con Google.
    /// </summary>
    [HttpGet("google")]
    public IActionResult IniciarGoogle([FromQuery] string? volver = "/")
    {
        var destinoSeguro = ObtenerDestinoSeguro(volver);
        var redirectUrl = Url.Action(nameof(CallbackGoogle), values: new { volver = destinoSeguro });
        var properties = signInManager.ConfigureExternalAuthenticationProperties(
            GoogleDefaults.AuthenticationScheme,
            redirectUrl);

        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Recibe el resultado del login externo de Google, crea la cuenta si es nueva
    /// con el rol <c>estudiante</c> y abre la cookie de sesión HttpOnly.
    /// </summary>
    [HttpGet("callback")]
    public async Task<IActionResult> CallbackGoogle([FromQuery] string? volver = "/")
    {
        var destinoSeguro = ObtenerDestinoSeguro(volver);
        var info = await signInManager.GetExternalLoginInfoAsync();

        if (info is null)
            return Redirect(AgregarError(destinoSeguro));

        // 1. Si ya existe el vínculo en AspNetUserLogins, iniciamos sesión directo.
        var ingreso = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider,
            info.ProviderKey,
            isPersistent: true,
            bypassTwoFactor: true);

        if (ingreso.Succeeded)
            return Redirect(destinoSeguro);

        if (ingreso.IsLockedOut)
            return Redirect(AgregarError(destinoSeguro));

        // 2. Primera vez con Google: necesitamos el email verificado.
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
            return Redirect(AgregarError(destinoSeguro));

        var usuario = await userManager.FindByEmailAsync(email);
        if (usuario is null)
        {
            usuario = new Usuario
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
            };

            var creado = await userManager.CreateAsync(usuario);
            if (!creado.Succeeded)
                return Redirect(AgregarError(destinoSeguro));

            var rolAsignado = await userManager.AddToRoleAsync(usuario, Roles.Estudiante);
            if (!rolAsignado.Succeeded)
                return Redirect(AgregarError(destinoSeguro));
        }

        var vinculado = await userManager.AddLoginAsync(usuario, info);
        if (!vinculado.Succeeded)
            return Redirect(AgregarError(destinoSeguro));

        await signInManager.SignInAsync(usuario, isPersistent: true);
        return Redirect(destinoSeguro);
    }

    /// <summary>
    /// Devuelve los datos básicos, roles y carreras administradas del usuario autenticado.
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UsuarioActualDto>> ObtenerActual(CancellationToken cancellationToken)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
            return Unauthorized();

        var roles = await userManager.GetRolesAsync(usuario);
        var centros = await dbContext.MiembrosCentros
            .Where(m => m.UsuarioId == usuario.Id && m.Centro.Activo)
            .OrderBy(m => m.Centro.Nombre)
            .Select(m => new CentroDelUsuarioDto(m.CentroId, m.Centro.Nombre, m.Cargo))
            .ToListAsync(cancellationToken);

        var invitaciones = await dbContext.InvitacionesCentros
            .CountAsync(i => i.UsuarioId == usuario.Id && i.Centro.Activo, cancellationToken);

        // Asignadas una por una, o por ser parte del centro que las tiene a cargo.
        var carreras = await dbContext.Carreras
            .Where(c => dbContext.AdministradoresCarreras.Any(ac => ac.UsuarioId == usuario.Id && ac.CarreraId == c.Id)
                || (c.Centro != null && c.Centro.Activo && c.Centro.Miembros.Any(m => m.UsuarioId == usuario.Id)))
            .Select(c => c.Id)
            .OrderBy(id => id)
            .ToListAsync(cancellationToken);

        var cursadas = await dbContext.CarrerasCursadas
            .Where(cc => cc.UsuarioId == usuario.Id)
            .Select(cc => cc.CarreraId)
            .OrderBy(id => id)
            .ToListAsync(cancellationToken);

        return new UsuarioActualDto(
            usuario.Id,
            usuario.Email ?? string.Empty,
            roles.ToList(),
            carreras,
            cursadas,
            centros,
            invitaciones);
    }

    /// <summary>
    /// Reemplaza las carreras que cursa el usuario autenticado.
    /// </summary>
    [Authorize]
    [HttpPut("me/carreras")]
    public async Task<IActionResult> GuardarCarrerasCursadas(
        CarrerasCursadasDto datos, CancellationToken cancellationToken)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
            return Unauthorized();

        var elegidas = datos.CarreraIds.Distinct().ToList();
        var validas = await dbContext.Carreras
            .CountAsync(c => c.Activa && elegidas.Contains(c.Id), cancellationToken);
        if (validas != elegidas.Count)
            return Problem("Alguna de las carreras ya no está disponible.", statusCode: StatusCodes.Status400BadRequest);

        var actuales = await dbContext.CarrerasCursadas
            .Where(cc => cc.UsuarioId == usuario.Id)
            .ToListAsync(cancellationToken);

        dbContext.CarrerasCursadas.RemoveRange(actuales.Where(cc => !elegidas.Contains(cc.CarreraId)));
        dbContext.CarrerasCursadas.AddRange(elegidas
            .Except(actuales.Select(cc => cc.CarreraId))
            .Select(id => new CarreraCursada { UsuarioId = usuario.Id, CarreraId = id }));
        await dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Cierra la sesión actual borrando la cookie HttpOnly.
    /// </summary>
    [HttpPost("logout")]
    public async Task<IActionResult> CerrarSesion()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    private string ObtenerDestinoSeguro(string? volver) =>
        !string.IsNullOrWhiteSpace(volver) && Url.IsLocalUrl(volver) ? volver : "/";

    private static string AgregarError(string destino) =>
        destino.Contains('?') ? $"{destino}&error_sesion=1" : $"{destino}?error_sesion=1";
}
