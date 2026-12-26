namespace Api.Models;

/// <summary>
/// Carrera del listado. La carga inicial está en la migración <c>AgregarCarreras</c>;
/// después la mantiene el rol <see cref="Roles.Administrador"/> desde el panel.
/// </summary>
public class Carrera
{
    /// <summary>Tipos admitidos, iguales a los títulos de <c>grupos</c> en <c>apps/web/src/data/carreras.ts</c>.</summary>
    public static readonly IReadOnlyList<string> Tipos =
        ["Ingenierías", "Licenciaturas y Contador Público", "Profesorados", "Pregrado"];

    /// <summary>Va en la dirección (<c>/carreras/{id}</c>), por eso no se modifica.</summary>
    public string Id { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Nombre para lugares angostos.</summary>
    public string Corto { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    /// <summary>Las inactivas no se listan ni se pueden elegir. No se borran, para conservar los vínculos.</summary>
    public bool Activa { get; set; } = true;

    /// <summary>
    /// Centros responsables: uno para toda la carrera o varios, según la sede.
    /// Sin un centro activo a cargo, la carrera no está abierta.
    /// </summary>
    public ICollection<Centro> Centros { get; set; } = [];

    public ICollection<PlanEstudio> Planes { get; set; } = [];
}
