using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

/// <summary>Centro a cargo de una carrera. <c>Sedes</c> va vacío si la representa en todas.</summary>
public record CentroACargoDto(string Nombre, bool TodasLasSedes, IReadOnlyList<string> Sedes);

/// <param name="Centros">Centros activos a cargo. Con al menos uno, la carrera está abierta.</param>
public record CarreraDto(
    string Id, string Nombre, string Corto, string Tipo, bool Activa,
    IReadOnlyList<CentroACargoDto> Centros);

public record CrearCarreraDto(
    [Required, StringLength(64), RegularExpression(Formatos.Identificador)] string Id,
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
