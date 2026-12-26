using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

/// <summary>Datos públicos de un centro activo. No incluye a sus miembros.</summary>
public record CentroDto(string Id, string Nombre, IReadOnlyList<string> Carreras, IReadOnlyList<string> Sedes);

public record CentroAdministradoDto(string Id, string Nombre, bool Activo, IReadOnlyList<string> SedeIds);

public record CentroDelUsuarioDto(string Id, string Nombre, string Cargo);

/// <param name="Pendiente">Todavía no aceptó la invitación, así que no es parte del centro.</param>
public record MiembroDto(Guid UsuarioId, string Email, string Cargo, bool Pendiente);

public record InvitacionDto(string CentroId, string Centro, string Cargo, DateTimeOffset CreadaEn);

public record CrearCentroDto(
    [Required, StringLength(64), RegularExpression(Formatos.Identificador)] string Id,
    [Required, StringLength(200)] string Nombre,
    [Required, MaxLength(50)] IReadOnlyList<string> SedeIds);

public record EditarCentroDto(
    [Required, StringLength(200)] string Nombre,
    [Required] bool? Activo,
    [Required, MaxLength(50)] IReadOnlyList<string> SedeIds);

public record InvitarMiembroDto(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required] string Cargo);
