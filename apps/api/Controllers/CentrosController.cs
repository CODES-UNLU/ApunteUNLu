using System.Security.Claims;
using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/centros")]
public class CentrosController(AppDbContext dbContext, UserManager<Usuario> userManager) : ControllerBase
{
    /// <summary>Centros activos, con sus carreras y sedes. Es público.</summary>
    [HttpGet]
    public Task<List<CentroDto>> Listar(CancellationToken cancellationToken) =>
        dbContext.Centros
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .Select(c => new CentroDto(
                c.Id,
                c.Nombre,
                c.Carreras.Where(x => x.Activa).OrderBy(x => x.Nombre).Select(x => x.Nombre).ToList(),
                c.TodasLasSedes,
                c.Sedes.Where(s => s.Activa).OrderBy(s => s.Nombre).Select(s => s.Nombre).ToList()))
            .ToListAsync(cancellationToken);

    /// <summary>Todos los centros, incluidos los inactivos.</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpGet("todos")]
    public Task<List<CentroAdministradoDto>> ListarTodos(CancellationToken cancellationToken) =>
        dbContext.Centros
            .OrderBy(c => c.Nombre)
            .Select(c => new CentroAdministradoDto(
                c.Id, c.Nombre, c.Activo, c.TodasLasSedes,
                c.Sedes.Select(s => s.Id).ToList(), c.Carreras.Select(x => x.Id).ToList()))
            .ToListAsync(cancellationToken);

    [Authorize(Roles = Roles.Administrador)]
    [HttpPost]
    public async Task<ActionResult<CentroAdministradoDto>> Crear(
        CrearCentroDto datos, CancellationToken cancellationToken)
    {
        if (await dbContext.Centros.AnyAsync(c => c.Id == datos.Id, cancellationToken))
            return Problem("Ya existe un centro con ese identificador.", statusCode: StatusCodes.Status409Conflict);

        var sedes = await BuscarSedes(datos.TodasLasSedes!.Value ? [] : datos.SedeIds, cancellationToken);
        if (sedes is null)
            return Problem("Alguna de las sedes no existe.", statusCode: StatusCodes.Status400BadRequest);
        if (!datos.TodasLasSedes.Value && sedes.Count == 0)
            return Problem("Elegí al menos una sede.", statusCode: StatusCodes.Status400BadRequest);

        var carreras = await BuscarCarreras(datos.CarreraIds, cancellationToken);
        if (carreras is null)
            return Problem("Alguna de las carreras no existe.", statusCode: StatusCodes.Status400BadRequest);

        var centro = new Centro
        {
            Id = datos.Id,
            Nombre = datos.Nombre.Trim(),
            TodasLasSedes = datos.TodasLasSedes.Value,
            Sedes = sedes,
            Carreras = carreras,
        };
        dbContext.Centros.Add(centro);
        await dbContext.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ADto(centro));
    }

    [Authorize(Roles = Roles.Administrador)]
    [HttpPut("{id}")]
    public async Task<ActionResult<CentroAdministradoDto>> Editar(
        string id, EditarCentroDto datos, CancellationToken cancellationToken)
    {
        var centro = await dbContext.Centros
            .Include(c => c.Sedes)
            .Include(c => c.Carreras)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (centro is null)
            return NotFound();

        var sedes = await BuscarSedes(datos.TodasLasSedes!.Value ? [] : datos.SedeIds, cancellationToken);
        if (sedes is null)
            return Problem("Alguna de las sedes no existe.", statusCode: StatusCodes.Status400BadRequest);
        if (!datos.TodasLasSedes.Value && sedes.Count == 0)
            return Problem("Elegí al menos una sede.", statusCode: StatusCodes.Status400BadRequest);

        var carreras = await BuscarCarreras(datos.CarreraIds, cancellationToken);
        if (carreras is null)
            return Problem("Alguna de las carreras no existe.", statusCode: StatusCodes.Status400BadRequest);

        centro.Nombre = datos.Nombre.Trim();
        centro.Activo = datos.Activo!.Value;
        centro.TodasLasSedes = datos.TodasLasSedes.Value;
        centro.Sedes = sedes;
        centro.Carreras = carreras;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ADto(centro);
    }

    /// <summary>Miembros del centro e invitaciones pendientes. Solo para su conducción y los administradores generales.</summary>
    [Authorize]
    [HttpGet("{id}/miembros")]
    public async Task<ActionResult<List<MiembroDto>>> ListarMiembros(string id, CancellationToken cancellationToken)
    {
        if (!await PuedeAdministrar(id, cancellationToken))
            return Forbid();

        var miembros = await dbContext.MiembrosCentros
            .Where(m => m.CentroId == id)
            .Select(m => new MiembroDto(m.UsuarioId, m.Usuario.Email!, m.Cargo, false))
            .ToListAsync(cancellationToken);
        var invitados = await dbContext.InvitacionesCentros
            .Where(i => i.CentroId == id)
            .Select(i => new MiembroDto(i.UsuarioId, i.Usuario.Email!, i.Cargo, true))
            .ToListAsync(cancellationToken);

        return miembros.Concat(invitados)
            .OrderBy(m => m.Pendiente)
            .ThenBy(m => m.Cargo == Cargos.Presidencia ? 0 : m.Cargo == Cargos.Vicepresidencia ? 1 : 2)
            .ThenBy(m => m.Email)
            .ToList();
    }

    /// <summary>
    /// Invita a una cuenta: es parte del centro recién cuando acepta (ver <see cref="InvitacionesController"/>).
    /// Si ya es miembro o ya tiene una invitación, un administrador general puede cambiarle el cargo.
    /// </summary>
    [Authorize]
    [HttpPost("{id}/miembros")]
    public async Task<ActionResult<MiembroDto>> InvitarMiembro(
        string id, InvitarMiembroDto datos, CancellationToken cancellationToken)
    {
        if (!await PuedeAdministrar(id, cancellationToken))
            return Forbid();

        if (!Cargos.Todos.Contains(datos.Cargo))
            return Problem("El cargo no es válido.", statusCode: StatusCodes.Status400BadRequest);

        var esAdministrador = User.IsInRole(Roles.Administrador);
        if (datos.Cargo != Cargos.Miembro && !esAdministrador)
            return Forbid();

        if (!await dbContext.Centros.AnyAsync(c => c.Id == id, cancellationToken))
            return NotFound();

        var usuario = await userManager.FindByEmailAsync(datos.Email.Trim());
        if (usuario is null)
            return Problem(
                "No hay una cuenta con ese mail. Esa persona tiene que entrar a Apuntes al menos una vez.",
                statusCode: StatusCodes.Status400BadRequest);

        var miembro = await dbContext.MiembrosCentros.FindAsync([id, usuario.Id], cancellationToken);
        var invitacion = await dbContext.InvitacionesCentros.FindAsync([id, usuario.Id], cancellationToken);
        if (miembro is not null && !esAdministrador)
            return Problem("Esa cuenta ya es parte del centro.", statusCode: StatusCodes.Status409Conflict);
        if (invitacion is not null && !esAdministrador)
            return Problem("Esa cuenta ya tiene una invitación pendiente.", statusCode: StatusCodes.Status409Conflict);

        if (datos.Cargo != Cargos.Miembro && (
            await dbContext.MiembrosCentros.AnyAsync(
                m => m.CentroId == id && m.Cargo == datos.Cargo && m.UsuarioId != usuario.Id, cancellationToken)
            || await dbContext.InvitacionesCentros.AnyAsync(
                i => i.CentroId == id && i.Cargo == datos.Cargo && i.UsuarioId != usuario.Id, cancellationToken)))
            return Problem(
                $"El centro ya tiene {datos.Cargo}, o alguien invitado a ese cargo. Quitá primero a esa persona.",
                statusCode: StatusCodes.Status409Conflict);

        if (miembro is not null)
        {
            miembro.Cargo = datos.Cargo;
        }
        else if (invitacion is not null)
        {
            invitacion.Cargo = datos.Cargo;
        }
        else
        {
            dbContext.InvitacionesCentros.Add(
                new InvitacionCentro { CentroId = id, UsuarioId = usuario.Id, Cargo = datos.Cargo });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new MiembroDto(usuario.Id, usuario.Email!, datos.Cargo, miembro is null);
    }

    /// <summary>
    /// Quita a un miembro o cancela su invitación. A la presidencia y la vicepresidencia solo las quita un administrador general.
    /// </summary>
    [Authorize]
    [HttpDelete("{id}/miembros/{usuarioId:guid}")]
    public async Task<IActionResult> QuitarMiembro(string id, Guid usuarioId, CancellationToken cancellationToken)
    {
        if (!await PuedeAdministrar(id, cancellationToken))
            return Forbid();

        var miembro = await dbContext.MiembrosCentros.FindAsync([id, usuarioId], cancellationToken);
        var invitacion = await dbContext.InvitacionesCentros.FindAsync([id, usuarioId], cancellationToken);
        var cargo = miembro?.Cargo ?? invitacion?.Cargo;
        if (cargo is null)
            return NotFound();

        if (cargo != Cargos.Miembro && !User.IsInRole(Roles.Administrador))
            return Forbid();

        if (miembro is not null)
            dbContext.MiembrosCentros.Remove(miembro);
        if (invitacion is not null)
            dbContext.InvitacionesCentros.Remove(invitacion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>Se consulta en la base en cada pedido, así un cambio de cargo tiene efecto inmediato.</summary>
    private async Task<bool> PuedeAdministrar(string centroId, CancellationToken cancellationToken)
    {
        if (User.IsInRole(Roles.Administrador))
            return true;

        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId)
            && await dbContext.MiembrosCentros.AnyAsync(
                m => m.CentroId == centroId
                    && m.UsuarioId == usuarioId
                    && m.Cargo != Cargos.Miembro
                    && m.Centro.Activo,
                cancellationToken);
    }

    private async Task<List<Sede>?> BuscarSedes(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var elegidas = ids.Distinct().ToList();
        var sedes = await dbContext.Sedes.Where(s => elegidas.Contains(s.Id)).ToListAsync(cancellationToken);
        return sedes.Count == elegidas.Count ? sedes : null;
    }

    private async Task<List<Carrera>?> BuscarCarreras(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var elegidas = ids.Distinct().ToList();
        var carreras = await dbContext.Carreras.Where(c => elegidas.Contains(c.Id)).ToListAsync(cancellationToken);
        return carreras.Count == elegidas.Count ? carreras : null;
    }

    private static CentroAdministradoDto ADto(Centro c) =>
        new(c.Id, c.Nombre, c.Activo, c.TodasLasSedes,
            c.Sedes.Select(s => s.Id).ToList(), c.Carreras.Select(x => x.Id).ToList());
}
