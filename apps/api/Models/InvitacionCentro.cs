namespace Api.Models;

/// <summary>
/// Invitación pendiente a un centro. No da ningún permiso: al aceptarla se crea el
/// <see cref="MiembroCentro"/> y se borra, y al rechazarla o cancelarla solo se borra.
/// </summary>
public class InvitacionCentro
{
    public string CentroId { get; set; } = string.Empty;
    public Centro Centro { get; set; } = null!;

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public string Cargo { get; set; } = Cargos.Miembro;
    public DateTimeOffset CreadaEn { get; set; } = DateTimeOffset.UtcNow;
}
