namespace Api.Models;

/// <summary>Usuario que integra un centro de estudiantes, con su cargo.</summary>
public class MiembroCentro
{
    public string CentroId { get; set; } = string.Empty;
    public Centro Centro { get; set; } = null!;

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public string Cargo { get; set; } = Cargos.Miembro;
}

/// <summary>
/// Cargos de un centro. La presidencia y la vicepresidencia las asigna un administrador general;
/// ellas administran al resto de los miembros.
/// </summary>
public static class Cargos
{
    public const string Presidencia = "presidencia";
    public const string Vicepresidencia = "vicepresidencia";
    public const string Miembro = "miembro";

    public static readonly IReadOnlyList<string> Todos = [Presidencia, Vicepresidencia, Miembro];
}
