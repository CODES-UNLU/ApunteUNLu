using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

/// <param name="Centro">Nombre del centro a cargo, si está activo. Con centro, la carrera está abierta.</param>
public record CarreraDto(
    string Id, string Nombre, string Corto, string Tipo, bool Activa, string? CentroId, string? Centro);

public record CrearCarreraDto(
    [Required, StringLength(64), RegularExpression(Formatos.Identificador)] string Id,
    [Required, StringLength(200)] string Nombre,
    [Required, StringLength(60)] string Corto,
    [Required] string Tipo,
    string? CentroId);

public record EditarCarreraDto(
    [Required, StringLength(200)] string Nombre,
    [Required, StringLength(60)] string Corto,
    [Required] string Tipo,
    [Required] bool? Activa,
    string? CentroId);

/// <summary>
/// La UNLu permite cursar hasta dos carreras a la vez (artículo 14 del régimen de estudios, Resolución HCS N° 446/25).
/// </summary>
public record CarrerasCursadasDto(
    [Required, MinLength(1), MaxLength(2)] IReadOnlyList<string> CarreraIds);
