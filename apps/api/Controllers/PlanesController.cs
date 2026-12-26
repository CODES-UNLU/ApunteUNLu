using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Data;
using Api.DTOs;
using Api.Models;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/carreras/{carreraId}/planes")]
public class PlanesController(AppDbContext dbContext) : ControllerBase
{
    /// <summary>Rechaza los campos desconocidos, para que un nombre mal escrito no se pierda sin aviso.</summary>
    private static readonly JsonSerializerOptions Formato = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private const int MaximoErrores = 10;

    /// <summary>Planes de la carrera con sus materias, primero el vigente. Es público.</summary>
    [HttpGet]
    public async Task<ActionResult<List<PlanDto>>> Listar(string carreraId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Carreras.AnyAsync(c => c.Id == carreraId, cancellationToken))
            return NotFound();

        var planes = await dbContext.PlanesEstudio
            .AsNoTracking()
            .Include(p => p.Materias.OrderBy(m => m.Orden))
            .Where(p => p.CarreraId == carreraId)
            .OrderByDescending(p => p.Vigente)
            .ThenByDescending(p => p.Numero)
            .ToListAsync(cancellationToken);
        return planes.ConvertAll(ADto);
    }

    /// <summary>
    /// Carga un plan. Si ya existe uno con ese número, lo reemplaza entero.
    /// Recibe el JSON sin interpretar para poder explicar qué está mal.
    /// </summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpPut]
    public async Task<ActionResult<PlanDto>> Cargar(
        string carreraId, [FromBody] JsonElement contenido, CancellationToken cancellationToken)
    {
        PlanDto? datos;
        try
        {
            datos = contenido.Deserialize<PlanDto>(Formato);
        }
        catch (JsonException error)
        {
            return Invalido([$"El JSON no tiene el formato esperado en {error.Path}."]);
        }

        if (datos is null)
            return Invalido(["El JSON está vacío."]);
        var errores = ValidadorPlan.Validar(datos);
        if (errores.Count > 0)
            return Invalido(errores);

        if (!await dbContext.Carreras.AnyAsync(c => c.Id == carreraId, cancellationToken))
            return NotFound();

        await using var transaccion = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var otros = await dbContext.PlanesEstudio
            .AsNoTracking()
            .Include(p => p.Materias)
            .Where(p => p.CarreraId == carreraId)
            .ToListAsync(cancellationToken);
        var previas = otros.Find(p => p.Numero == datos.Plan)?.Materias.ToDictionary(m => m.Codigo)
            ?? [];
        otros.RemoveAll(p => p.Numero == datos.Plan);

        var plan = new PlanEstudio
        {
            CarreraId = carreraId,
            Numero = datos.Plan!,
            Vigente = datos.Vigente!.Value,
            PlanAnterior = datos.PlanAnterior,
            Fuente = datos.Fuente,
            Materias = datos.Materias!.Select((m, orden) => new MateriaPlan
            {
                Codigo = m!.Codigo!,
                Orden = orden,
                Nombre = m.Nombre!.Trim(),
                Anio = m.Anio,
                Cuatrimestre = m.Cuatrimestre,
                HorasSemanales = m.HorasSemanales,
                HorasTotales = m.HorasTotales,
                Correlativas = [.. (m.Correlativas ?? []).Distinct()],
                Requisito = string.IsNullOrWhiteSpace(m.Requisito) ? null : m.Requisito.Trim(),
                CodigoInterno = m.CodigoInterno ?? false,
                Equivalencias = m.Equivalencias is null
                    ? previas.GetValueOrDefault(m.Codigo!)?.Equivalencias ?? []
                    : [.. m.Equivalencias.Distinct()],
                AclaracionEquivalencias = m.AclaracionEquivalencias is null
                    ? previas.GetValueOrDefault(m.Codigo!)?.AclaracionEquivalencias
                    : string.IsNullOrWhiteSpace(m.AclaracionEquivalencias) ? null : m.AclaracionEquivalencias.Trim(),
                Icono = m.Icono ?? previas.GetValueOrDefault(m.Codigo!)?.Icono,
            }).ToList(),
        };

        // También los planes que toman equivalencias de este: no pueden quedar apuntando a una materia que ya no está.
        errores = [.. ErroresDeEquivalencias(plan, otros), .. otros
            .Where(p => p.PlanAnterior == plan.Numero)
            .SelectMany(p => ErroresDeEquivalencias(p, [plan]))];
        if (errores.Count > 0)
            return Invalido(errores);

        if (plan.Vigente)
            await dbContext.PlanesEstudio
                .Where(p => p.CarreraId == carreraId && p.Vigente)
                .ExecuteUpdateAsync(p => p.SetProperty(x => x.Vigente, false), cancellationToken);
        await dbContext.PlanesEstudio
            .Where(p => p.CarreraId == carreraId && p.Numero == plan.Numero)
            .ExecuteDeleteAsync(cancellationToken);
        dbContext.PlanesEstudio.Add(plan);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        return ADto(plan);
    }

    /// <summary>Quita un plan, por ejemplo si se cargó en la carrera equivocada.</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpDelete("{numero}")]
    public async Task<IActionResult> Quitar(string carreraId, string numero, CancellationToken cancellationToken)
    {
        var dependiente = await dbContext.PlanesEstudio
            .Where(p => p.CarreraId == carreraId && p.PlanAnterior == numero
                && p.Materias.Any(m => m.Equivalencias.Length > 0))
            .Select(p => p.Numero)
            .FirstOrDefaultAsync(cancellationToken);
        if (dependiente is not null)
            return Problem(
                $"No se puede quitar: el plan {dependiente} tiene equivalencias con este.",
                statusCode: StatusCodes.Status409Conflict);

        await using var transaccion = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.CarrerasCursadas
            .Where(cc => cc.CarreraId == carreraId && cc.PlanNumero == numero)
            .ExecuteUpdateAsync(cc => cc.SetProperty(x => x.PlanNumero, (string?)null), cancellationToken);
        var quitados = await dbContext.PlanesEstudio
            .Where(p => p.CarreraId == carreraId && p.Numero == numero)
            .ExecuteDeleteAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return quitados == 0 ? NotFound() : NoContent();
    }

    private static IEnumerable<string> ErroresDeEquivalencias(PlanEstudio plan, List<PlanEstudio> otros)
    {
        if (plan.Materias.All(m => m.Equivalencias.Length == 0))
            yield break;

        var anterior = otros.Find(p => p.Numero == plan.PlanAnterior);
        if (anterior is null)
        {
            yield return plan.PlanAnterior is null
                ? $"El plan {plan.Numero} tiene equivalencias, pero no indica su plan anterior."
                : $"El plan {plan.Numero} tiene equivalencias: primero hay que cargar el plan {plan.PlanAnterior}.";
            yield break;
        }

        var codigos = anterior.Materias.Select(m => m.Codigo).ToHashSet();
        foreach (var materia in plan.Materias)
            foreach (var codigo in materia.Equivalencias.Where(c => c is null || !codigos.Contains(c)))
                yield return $"{materia.Codigo} (plan {plan.Numero}): la equivalencia {codigo} no está en el plan {anterior.Numero}.";
    }

    private ObjectResult Invalido(List<string> errores)
    {
        var detalle = string.Join('\n', errores.Take(MaximoErrores));
        if (errores.Count > MaximoErrores)
            detalle += $"\nY {errores.Count - MaximoErrores} errores más.";
        return Problem(detalle, statusCode: StatusCodes.Status400BadRequest);
    }

    private static PlanDto ADto(PlanEstudio plan) => new(
        plan.Numero, plan.Vigente, plan.PlanAnterior, plan.Fuente,
        plan.Materias.Select(m => new MateriaPlanDto(
            m.Codigo, m.Nombre, m.Anio, m.Cuatrimestre, m.HorasSemanales, m.HorasTotales,
            m.Correlativas, m.Requisito, m.CodigoInterno, m.Equivalencias, m.AclaracionEquivalencias,
            m.Icono)).ToList());
}
