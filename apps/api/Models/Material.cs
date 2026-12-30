namespace Api.Models;

/// <summary>
/// Apunte, parcial o final que subió un estudiante. Siempre es un PDF ya limpio de datos ocultos.
/// No lo ve nadie más que quien revisa hasta que se aprueba.
/// </summary>
public class Material
{
    /// <summary>También es el nombre del archivo en los almacenamientos: así no revela nada de quien lo subió.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    public string CarreraId { get; set; } = string.Empty;
    public Carrera Carrera { get; set; } = null!;

    /// <summary>
    /// Plan y código que eligió quien lo subió. No son claves foráneas porque los planes se reemplazan enteros.
    /// </summary>
    public string PlanNumero { get; set; } = string.Empty;
    public string MateriaCodigo { get; set; } = string.Empty;

    /// <summary>SHA-256 de lo que se subió. Vacío cuando el archivo ya se borró, para que se pueda volver a subir.</summary>
    public string? HashOriginal { get; set; }

    /// <summary>SHA-256 del PDF limpio: reconoce a quien vuelve a subir algo que descargó del sitio.</summary>
    public string? HashArchivo { get; set; }

    public int Paginas { get; set; }
    public long Tamano { get; set; }

    /// <summary>Vacío si se borró la cuenta.</summary>
    public Guid? SubidoPorId { get; set; }
    public Usuario? SubidoPor { get; set; }
    public DateTimeOffset SubidoEn { get; set; } = DateTimeOffset.UtcNow;

    public string Estado { get; set; } = EstadosMaterial.Pendiente;
    public DateTimeOffset? DecididoEn { get; set; }
    public string? MotivoRechazo { get; set; }

    /// <summary>Quien lo subió ya vio la decisión en sus notificaciones.</summary>
    public bool AvisoVisto { get; set; } = true;

    /// <summary>Hasta que se aprueba es provisorio: lo pone quien sube el archivo y puede faltar.</summary>
    public string? Titulo { get; set; }

    // Los completa quien lo aprueba, que también confirma el título.
    public string? Tipo { get; set; }
    public int? Anio { get; set; }

    /// <summary>Agrupación opcional dentro de su tipo, como «Cap 1» o «Resúmenes».</summary>
    public string? Carpeta { get; set; }

    // Dónde está el archivo. Los mantiene TareasMaterial.
    public bool EnPendientes { get; set; }
    public bool EnPublicados { get; set; }

    /// <summary>
    /// Está completo en Google Drive. Si además no está en publicados, en el sitio se abre solo la primera página.
    /// </summary>
    public bool EnArchivo { get; set; }

    /// <summary>
    /// Última vez que se intentó mandar al archivo o traer de ahí. Limita cuánto se mueve por día y cada cuánto se reintenta.
    /// </summary>
    public DateTimeOffset? MovidoEn { get; set; }

    /// <summary>
    /// Hay una imagen de la primera página en los publicados. La arma el navegador de quien aprueba, así que puede faltar.
    /// </summary>
    public bool TieneMiniatura { get; set; }

    /// <summary>Última vez que alguien abrió el archivo completo o, si nadie lo abrió, cuándo se aprobó.</summary>
    public DateTimeOffset UltimaLectura { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Cuántas veces se abrió ya publicado, hasta una por persona y por día. No se guarda quién lo abrió.
    /// </summary>
    public int Visitas { get; set; }

    /// <summary>Evita que dos personas decidan a la vez.</summary>
    public uint Version { get; set; }

    public ICollection<DecisionMaterial> Decisiones { get; set; } = [];
    public ICollection<PedidoArchivo> Pedidos { get; set; } = [];
}

/// <summary>Registro de cada decisión, para que la administración general pueda controlarlas.</summary>
public class DecisionMaterial
{
    public long Id { get; set; }

    public Guid MaterialId { get; set; }
    public Material Material { get; set; } = null!;

    public Guid? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public string Accion { get; set; } = string.Empty;
    public string? Motivo { get; set; }
    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Alguien quiere abrir completo un material archivado. Se borra cuando ve el aviso de que ya está disponible.
/// </summary>
public class PedidoArchivo
{
    public Guid MaterialId { get; set; }
    public Material Material { get; set; } = null!;

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.UtcNow;
}

public static class EstadosMaterial
{
    public const string Pendiente = "pendiente";
    public const string Aprobado = "aprobado";
    public const string Rechazado = "rechazado";
}

/// <summary>Coinciden con los de <c>apps/web/src/data/tipos.ts</c>.</summary>
public static class TiposMaterial
{
    public static readonly IReadOnlyList<string> Todos = ["apuntes", "parciales", "finales"];
}
