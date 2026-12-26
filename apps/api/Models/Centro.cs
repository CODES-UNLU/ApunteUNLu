namespace Api.Models;

/// <summary>
/// Centro de estudiantes. Una carrera está abierta solo si tiene un centro activo a cargo.
/// </summary>
public class Centro
{
    public string Id { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Al desactivarlo, sus carreras se cierran y su conducción deja de administrar.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Representa a sus carreras en todas las sedes donde se dictan. Si no, solo en <see cref="Sedes"/>.</summary>
    public bool TodasLasSedes { get; set; }

    public ICollection<Sede> Sedes { get; set; } = [];
    public ICollection<Carrera> Carreras { get; set; } = [];
    public ICollection<MiembroCentro> Miembros { get; set; } = [];
}
