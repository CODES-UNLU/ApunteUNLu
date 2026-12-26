namespace Api.DTOs;

/// <param name="PlanesCursados">Plan de cada carrera que cursa, solo de las que lo indicó.</param>
public record UsuarioActualDto(
    Guid Id,
    string Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> CarrerasAdministradas,
    IReadOnlyList<string> CarrerasCursadas,
    IReadOnlyDictionary<string, string> PlanesCursados,
    IReadOnlyList<CentroDelUsuarioDto> Centros,
    int InvitacionesPendientes);
