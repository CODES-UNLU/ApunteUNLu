namespace Api.Models;

/// <summary>Carrera que un usuario declaró estar cursando.</summary>
public class CarreraCursada
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public string CarreraId { get; set; } = string.Empty;
    public Carrera Carrera { get; set; } = null!;

    /// <summary>
    /// Plan que cursa, si lo indicó. No es una clave foránea porque al recargar un plan se borra y se vuelve a crear.
    /// </summary>
    public string? PlanNumero { get; set; }
}
