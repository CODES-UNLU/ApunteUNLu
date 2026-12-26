namespace Api.Models;

/// <summary>
/// Plan de estudios de una carrera. Se carga entero desde un JSON (ver <c>docs/planes-y-equivalencias.md</c>).
/// Pueden convivir varios: el vigente y los anteriores que todavía se cursan.
/// </summary>
public class PlanEstudio
{
    public string CarreraId { get; set; } = string.Empty;
    public Carrera Carrera { get; set; } = null!;

    /// <summary>Número oficial, por ejemplo <c>17.14</c>.</summary>
    public string Numero { get; set; } = string.Empty;

    /// <summary>El que cursan los ingresantes. Hay uno solo por carrera.</summary>
    public bool Vigente { get; set; }

    /// <summary>Número del plan del que vienen las equivalencias.</summary>
    public string? PlanAnterior { get; set; }

    /// <summary>Página oficial de donde salieron los datos.</summary>
    public string? Fuente { get; set; }

    public ICollection<MateriaPlan> Materias { get; set; } = [];
}
