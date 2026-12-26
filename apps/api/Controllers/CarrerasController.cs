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

        if (!await CentroValido(datos.CentroId, cancellationToken))
            return CentroInvalido();

        if (await dbContext.Carreras.AnyAsync(c => c.Id == datos.Id, cancellationToken))
            return Problem("Ya existe una carrera con ese identificador.", statusCode: StatusCodes.Status409Conflict);

        var carrera = new Carrera
        {
            Id = datos.Id,
            Nombre = datos.Nombre.Trim(),
            Corto = datos.Corto.Trim(),
            Tipo = datos.Tipo,
            CentroId = datos.CentroId,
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

        if (!await CentroValido(datos.CentroId, cancellationToken))
            return CentroInvalido();

        var carrera = await dbContext.Carreras.FindAsync([id], cancellationToken);
        if (carrera is null)
            return NotFound();

        carrera.Nombre = datos.Nombre.Trim();
        carrera.Corto = datos.Corto.Trim();
        carrera.Tipo = datos.Tipo;
        carrera.Activa = datos.Activa!.Value;
        carrera.CentroId = datos.CentroId;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await Obtener(carrera.Id, cancellationToken);
    }

    private ObjectResult TipoInvalido() =>
        Problem("El tipo de carrera no es válido.", statusCode: StatusCodes.Status400BadRequest);

    private static Task<List<CarreraDto>> Consultar(IQueryable<Carrera> carreras, CancellationToken cancellationToken) =>
        carreras
            .OrderBy(c => c.Nombre)
            .Select(c => new CarreraDto(
                c.Id, c.Nombre, c.Corto, c.Tipo, c.Activa, c.CentroId,
                c.Centro != null && c.Centro.Activo ? c.Centro.Nombre : null))
            .ToListAsync(cancellationToken);

    private async Task<CarreraDto> Obtener(string id, CancellationToken cancellationToken) =>
        (await Consultar(dbContext.Carreras.Where(c => c.Id == id), cancellationToken)).Single();

    private async Task<bool> CentroValido(string? centroId, CancellationToken cancellationToken) =>
        centroId is null || await dbContext.Centros.AnyAsync(c => c.Id == centroId, cancellationToken);

    private ObjectResult CentroInvalido() =>
        Problem("El centro no existe.", statusCode: StatusCodes.Status400BadRequest);
}
