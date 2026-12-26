using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record SedeDto(string Id, string Nombre, string Direccion, bool Activa);

public record CrearSedeDto(
    [Required, StringLength(64), RegularExpression(Formatos.Identificador)] string Id,
    [Required, StringLength(200)] string Nombre,
    [Required, StringLength(300)] string Direccion);

public record EditarSedeDto(
    [Required, StringLength(200)] string Nombre,
    [Required, StringLength(300)] string Direccion,
    [Required] bool? Activa);
