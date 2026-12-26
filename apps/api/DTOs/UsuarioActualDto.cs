namespace Api.DTOs;

public record UsuarioActualDto(
    Guid Id,
    string Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> CarrerasAdministradas,
    IReadOnlyList<string> CarrerasCursadas,
    IReadOnlyList<CentroDelUsuarioDto> Centros,
    int InvitacionesPendientes);
