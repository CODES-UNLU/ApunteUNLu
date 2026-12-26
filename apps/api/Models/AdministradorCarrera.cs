namespace Api.Models;

/// <summary>
/// Asigna a un usuario permisos de administrador sobre una carrera específica.
/// Los roles de Identity son globales, por eso la administración por carrera se modela acá.
/// </summary>
public class AdministradorCarrera
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public string CarreraId { get; set; } = string.Empty;
    public Carrera Carrera { get; set; } = null!;

    public DateTimeOffset AsignadoEn { get; set; } = DateTimeOffset.UtcNow;
}
