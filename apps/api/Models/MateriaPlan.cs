namespace Api.Models;

/// <summary>Materia dentro de un plan. La que está en dos planes con el mismo código tiene una fila en cada uno.</summary>
public class MateriaPlan
{
    public string CarreraId { get; set; } = string.Empty;
    public string PlanNumero { get; set; } = string.Empty;
    public PlanEstudio Plan { get; set; } = null!;

    public string Codigo { get; set; } = string.Empty;

    /// <summary>Lugar en el plan oficial.</summary>
    public int Orden { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Nombre de un ícono de Lucide, como <c>database</c>. Vacío muestra un libro.</summary>
    public string? Icono { get; set; }

    /// <summary>Vacío si el plan no le fija un año, como la tesina.</summary>
    public int? Anio { get; set; }

    /// <summary>Cuatrimestre contado desde el inicio de la carrera. Vacío si no tiene uno fijo o es anual.</summary>
    public int? Cuatrimestre { get; set; }

    public int? HorasSemanales { get; set; }
    public int? HorasTotales { get; set; }

    /// <summary>Códigos de materias de este mismo plan.</summary>
    public string[] Correlativas { get; set; } = [];

    /// <summary>Condición que no es una materia puntual, por ejemplo "IX cuatrimestre regular".</summary>
    public string? Requisito { get; set; }

    /// <summary>El código es nuestro, no de la UNLu, y no se muestra.</summary>
    public bool CodigoInterno { get; set; }

    /// <summary>
    /// Códigos del plan anterior que, aprobados todos juntos, dan por aprobada esta materia.
    /// Va solo del plan anterior a este, nunca al revés.
    /// </summary>
    public string[] Equivalencias { get; set; } = [];

    /// <summary>
    /// Lo que las equivalencias no alcanzan a decir: alternativas de planes más viejos o casos que se evalúan aparte.
    /// </summary>
    public string? AclaracionEquivalencias { get; set; }
}
