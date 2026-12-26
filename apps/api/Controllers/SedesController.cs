using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

/// <summary>Sedes que se pueden asignar a los centros. Las públicas salen con cada centro.</summary>
[ApiController]
[Authorize(Roles = Roles.Administrador)]
[Route("api/sedes")]
public class SedesController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public Task<List<SedeDto>> Listar(CancellationToken cancellationToken) =>
        dbContext.Sedes
            .OrderBy(s => s.Nombre)
            .Select(s => new SedeDto(s.Id, s.Nombre, s.Direccion, s.Activa))
            .ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<SedeDto>> Crear(CrearSedeDto datos, CancellationToken cancellationToken)
    {
        if (await dbContext.Sedes.AnyAsync(s => s.Id == datos.Id, cancellationToken))
            return Problem("Ya existe una sede con ese identificador.", statusCode: StatusCodes.Status409Conflict);

        var sede = new Sede { Id = datos.Id, Nombre = datos.Nombre.Trim(), Direccion = datos.Direccion.Trim() };
        dbContext.Sedes.Add(sede);
        await dbContext.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ADto(sede));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<SedeDto>> Editar(string id, EditarSedeDto datos, CancellationToken cancellationToken)
    {
        var sede = await dbContext.Sedes.FindAsync([id], cancellationToken);
        if (sede is null)
            return NotFound();

        sede.Nombre = datos.Nombre.Trim();
        sede.Direccion = datos.Direccion.Trim();
        sede.Activa = datos.Activa!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ADto(sede);
    }

    private static SedeDto ADto(Sede s) => new(s.Id, s.Nombre, s.Direccion, s.Activa);
}
