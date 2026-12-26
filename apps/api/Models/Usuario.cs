using Microsoft.AspNetCore.Identity;

namespace Api.Models;

/// <summary>
/// Cuenta de usuario gestionada por ASP.NET Core Identity.
/// El inicio de sesión es únicamente con Google, vinculado en <c>AspNetUserLogins</c>.
/// </summary>
public class Usuario : IdentityUser<Guid>
{
    public DateTimeOffset CreadoEn { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<AdministradorCarrera> CarrerasAdministradas { get; set; } = [];

    public ICollection<CarreraCursada> CarrerasCursadas { get; set; } = [];

    public ICollection<MiembroCentro> Centros { get; set; } = [];
}
