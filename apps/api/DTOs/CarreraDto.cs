using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record CarreraDto(string Id, string Nombre, string Corto, string Tipo, bool Activa);

public record CrearCarreraDto(
    [Required, StringLength(64), RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$")] string Id,
    [Required, StringLength(200)] string Nombre,
    [Required, StringLength(60)] string Corto,
    [Required] string Tipo);

public record EditarCarreraDto(
    [Required, StringLength(200)] string Nombre,
    [Required, StringLength(60)] string Corto,
    [Required] string Tipo,
    [Required] bool? Activa);

/// <summary>
/// La UNLu permite cursar hasta dos carreras a la vez (artículo 14 del régimen de estudios, Resolución HCS N° 446/25).
/// </summary>
public record CarrerasCursadasDto(
    [Required, MinLength(1), MaxLength(2)] IReadOnlyList<string> CarreraIds);
