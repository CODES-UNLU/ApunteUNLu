using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/carreras")]
public class CarrerasController(AppDbContext dbContext) : ControllerBase
{
    /// <summary>Carreras activas. Es público.</summary>
    [HttpGet]
    public Task<List<CarreraDto>> Listar(CancellationToken cancellationToken) =>
        Consultar(dbContext.Carreras.Where(c => c.Activa), cancellationToken);

    /// <summary>Todas las carreras, incluidas las inactivas.</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpGet("todas")]
    public Task<List<CarreraDto>> ListarTodas(CancellationToken cancellationToken) =>
        Consultar(dbContext.Carreras, cancellationToken);

    [Authorize(Roles = Roles.Administrador)]
    [HttpPost]
    public async Task<ActionResult<CarreraDto>> Crear(CrearCarreraDto datos, CancellationToken cancellationToken)
    {
        if (!Carrera.Tipos.Contains(datos.Tipo))
            return TipoInvalido();

        if (await dbContext.Carreras.AnyAsync(c => c.Id == datos.Id, cancellationToken))
            return Problem("Ya existe una carrera con ese identificador.", statusCode: StatusCodes.Status409Conflict);

        var carrera = new Carrera
        {
            Id = datos.Id,
            Nombre = datos.Nombre.Trim(),
            Corto = datos.Corto.Trim(),
            Tipo = datos.Tipo,
        };
        dbContext.Carreras.Add(carrera);
        await dbContext.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, await Obtener(carrera.Id, cancellationToken));
    }

    [Authorize(Roles = Roles.Administrador)]
    [HttpPut("{id}")]
    public async Task<ActionResult<CarreraDto>> Editar(
        string id, EditarCarreraDto datos, CancellationToken cancellationToken)
    {
        if (!Carrera.Tipos.Contains(datos.Tipo))
            return TipoInvalido();

        var carrera = await dbContext.Carreras.FindAsync([id], cancellationToken);
        if (carrera is null)
            return NotFound();

        carrera.Nombre = datos.Nombre.Trim();
        carrera.Corto = datos.Corto.Trim();
        carrera.Tipo = datos.Tipo;
        carrera.Activa = datos.Activa!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await Obtener(carrera.Id, cancellationToken);
    }

    private ObjectResult TipoInvalido() =>
        Problem("El tipo de carrera no es válido.", statusCode: StatusCodes.Status400BadRequest);

    private static Task<List<CarreraDto>> Consultar(IQueryable<Carrera> carreras, CancellationToken cancellationToken) =>
        carreras
            .OrderBy(c => c.Nombre)
            .Select(c => new CarreraDto(
                c.Id, c.Nombre, c.Corto, c.Tipo, c.Activa,
                c.Centros.Where(x => x.Activo).OrderBy(x => x.Nombre).Select(x => new CentroACargoDto(
                    x.Nombre,
                    x.TodasLasSedes,
                    x.Sedes.Where(s => s.Activa).OrderBy(s => s.Nombre).Select(s => s.Nombre).ToList())).ToList(),
                c.Planes.OrderByDescending(p => p.Vigente).ThenByDescending(p => p.Numero)
                    .Select(p => new PlanListadoDto(p.Numero, p.Vigente)).ToList()))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    private async Task<CarreraDto> Obtener(string id, CancellationToken cancellationToken) =>
        (await Consultar(dbContext.Carreras.Where(c => c.Id == id), cancellationToken)).Single();
}
