namespace Api.Models;

/// <summary>
/// Nombres de roles globales de ASP.NET Core Identity.
/// La administración de cada carrera se asigna por separado en <see cref="AdministradorCarrera"/>.
/// </summary>
public static class Roles
{
    public const string Estudiante = "estudiante";

    /// <summary>Rango más alto: administra el sitio entero. Se asigna a mano en la base (ver README).</summary>
    public const string Administrador = "administrador";
}
