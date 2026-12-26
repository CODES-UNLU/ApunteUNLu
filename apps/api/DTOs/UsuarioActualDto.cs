namespace Api.DTOs;

/// <param name="PlanesCursados">Plan de cada carrera que cursa, solo de las que lo indicó.</param>
/// <param name="AvisosMaterial">Decisiones sobre lo que subió y archivos que pidió, que todavía no vio.</param>
/// <param name="PedidosDeArchivos">Materiales archivados que alguien pidió. Solo para la administración general.</param>
public record UsuarioActualDto(
    Guid Id,
    string Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> CarrerasAdministradas,
    IReadOnlyList<string> CarrerasCursadas,
    IReadOnlyDictionary<string, string> PlanesCursados,
    IReadOnlyList<CentroDelUsuarioDto> Centros,
    int InvitacionesPendientes,
    int AvisosMaterial,
    int PedidosDeArchivos);
