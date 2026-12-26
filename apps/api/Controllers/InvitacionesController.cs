using System.Security.Claims;
using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

/// <summary>Invitaciones que recibió el usuario autenticado. Nadie puede ver ni responder las de otra persona.</summary>
[ApiController]
[Authorize]
[Route("api/invitaciones")]
public class InvitacionesController(AppDbContext dbContext) : ControllerBase
{
    private Guid UsuarioId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public Task<List<InvitacionDto>> Listar(CancellationToken cancellationToken) =>
        dbContext.InvitacionesCentros
            .Where(i => i.UsuarioId == UsuarioId && i.Centro.Activo)
            .OrderByDescending(i => i.CreadaEn)
            .Select(i => new InvitacionDto(i.CentroId, i.Centro.Nombre, i.Cargo, i.CreadaEn))
            .ToListAsync(cancellationToken);

    [HttpPost("{centroId}/aceptar")]
    public async Task<IActionResult> Aceptar(string centroId, CancellationToken cancellationToken)
    {
        var invitacion = await dbContext.InvitacionesCentros.SingleOrDefaultAsync(
            i => i.CentroId == centroId && i.UsuarioId == UsuarioId && i.Centro.Activo, cancellationToken);
        if (invitacion is null)
            return YaNoEsta();

        dbContext.MiembrosCentros.Add(new MiembroCentro
        {
            CentroId = centroId,
            UsuarioId = UsuarioId,
            Cargo = invitacion.Cargo,
        });
        dbContext.InvitacionesCentros.Remove(invitacion);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Se canceló o se ocupó el cargo mientras tanto.
            return Problem(
                "No pudimos sumarte: la invitación cambió. Consultá con el centro.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return NoContent();
    }

    [HttpDelete("{centroId}")]
    public async Task<IActionResult> Rechazar(string centroId, CancellationToken cancellationToken)
    {
        var borradas = await dbContext.InvitacionesCentros
            .Where(i => i.CentroId == centroId && i.UsuarioId == UsuarioId)
            .ExecuteDeleteAsync(cancellationToken);
        return borradas == 0 ? YaNoEsta() : NoContent();
    }

    private ObjectResult YaNoEsta() =>
        Problem("Esta invitación ya no está disponible.", statusCode: StatusCodes.Status404NotFound);
}
