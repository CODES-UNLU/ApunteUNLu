using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

/// <summary>Material publicado. No dice quién lo subió.</summary>
/// <param name="Carpeta">Agrupación opcional dentro de su tipo, como «Cap 1» o «Resúmenes».</param>
/// <param name="PlanNumero">Plan que eligió quien lo subió. Puede ser otro si el material viene de una equivalencia.</param>
/// <param name="MateriaCodigo">Puede ser el de una materia equivalente a la que se consultó.</param>
/// <param name="Archivado">Solo se puede abrir la primera página. El resto hay que pedirlo.</param>
/// <param name="Pedido">El usuario ya lo pidió.</param>
/// <param name="Visitas">Cuántas veces se abrió, hasta una por persona y por día.</param>
/// <param name="Miniatura">Enlace que vence a la imagen de la primera página. Vacío si no tiene.</param>
public record MaterialDto(
    Guid Id, string Tipo, string Titulo, int? Anio, string? Carpeta, int Paginas, long Tamano, string PlanNumero,
    string MateriaCodigo, bool Archivado, bool Pedido, int Visitas, string? Miniatura = null)
{
    public const int LargoTitulo = 120;
    public const int LargoCarpeta = 80;
    public const int LargoMotivo = 500;
}

/// <summary>Lo que ve quien subió el material.</summary>
/// <param name="Materia">Vacío si la materia ya no está en el plan.</param>
public record AporteDto(
    Guid Id, string Carrera, string? Materia, string Estado, string? Titulo, string? MotivoRechazo,
    DateTimeOffset SubidoEn, DateTimeOffset? DecididoEn, bool AvisoVisto);

/// <summary>Material archivado que alguien pidió. Lo ve la administración general, sin saber quién lo pidió.</summary>
/// <param name="Archivo">Nombre con el que está guardado en el archivo.</param>
public record PedidoArchivoDto(
    Guid Id, string Archivo, string Carrera, string? Materia, string Titulo, int? Anio, int Paginas, long Tamano,
    int Cantidad, DateTimeOffset PrimerPedido);

/// <summary>Material que el usuario había pedido y ya se puede abrir completo.</summary>
public record PedidoListoDto(Guid Id, string Titulo);

/// <summary>Lo que ve quien revisa. No dice quién lo subió.</summary>
/// <param name="Titulo">Si está pendiente, el provisorio que puso quien lo subió. Puede faltar.</param>
/// <param name="DecididoPor">Solo lo recibe la administración general.</param>
/// <param name="SePuedeRevertir">Un rechazo deja de poder revertirse cuando se borra el archivo.</param>
/// <param name="FaltaMiniatura">Está publicado sin miniatura y se la puede crear.</param>
public record MaterialEnRevisionDto(
    Guid Id, string CarreraId, string Carrera, string PlanNumero, string MateriaCodigo, string? Materia,
    int Paginas, long Tamano, DateTimeOffset SubidoEn, string Estado,
    string? Tipo, string? Titulo, int? Anio, string? Carpeta, string? MotivoRechazo,
    DateTimeOffset? DecididoEn, string? DecididoPor, bool SePuedeRevertir, bool TieneArchivo,
    bool FaltaMiniatura);

/// <summary>Filtros del registro de revisiones. Los que faltan no filtran.</summary>
public class FiltroRegistroDto
{
    /// <summary>Para <see cref="AnioCursada"/> y <see cref="Cuatrimestre"/>: las materias que no tienen uno fijo.</summary>
    public const int SinFijo = 0;

    [Required, StringLength(64)] public string CarreraId { get; set; } = string.Empty;

    /// <summary>Busca en el título, la materia, el motivo del rechazo y el mail de quien revisó.</summary>
    [StringLength(100)] public string? Texto { get; set; }
    [StringLength(20)] public string? Estado { get; set; }
    [StringLength(20)] public string? Tipo { get; set; }

    /// <summary>El que eligió quien subió el material.</summary>
    [StringLength(20)] public string? Plan { get; set; }
    [StringLength(20)] public string? Materia { get; set; }
    public int? AnioCursada { get; set; }

    /// <summary>Contado desde el inicio de la carrera.</summary>
    public int? Cuatrimestre { get; set; }
    public Guid? RevisorId { get; set; }

    /// <summary>Días de la decisión, en hora argentina. Los dos se incluyen.</summary>
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }

    [Range(0, 10_000)] public int Pagina { get; set; }
}

/// <summary>Quién decidió sobre un material. No dice quién lo subió.</summary>
/// <param name="Materia">Vacío si la materia ya no está en el plan.</param>
/// <param name="DecididoPor">Vacío si se borró la cuenta.</param>
public record RevisionRegistradaDto(
    Guid Id, string Estado, string? Tipo, string? Titulo, int? Anio, string? Carpeta, string PlanNumero,
    string MateriaCodigo, string? Materia, string? MotivoRechazo, DateTimeOffset DecididoEn, string? DecididoPor,
    bool TieneArchivo);

/// <param name="Total">Cuántas cumplen los filtros, contando las otras páginas.</param>
public record RegistroDto(int Total, IReadOnlyList<RevisionRegistradaDto> Revisiones);

/// <summary>Carrera cuyo registro puede ver el usuario, con quienes revisaron algo en ella.</summary>
public record CarreraConRegistroDto(string Id, string Nombre, IReadOnlyList<RevisorDto> Revisores);

public record RevisorDto(Guid Id, string Email);

public class SubirMaterialDto
{
    [Required, StringLength(64)] public string CarreraId { get; set; } = string.Empty;
    [Required, StringLength(20)] public string PlanNumero { get; set; } = string.Empty;
    [Required, StringLength(20)] public string MateriaCodigo { get; set; } = string.Empty;

    /// <summary>Provisorio: lo confirma o lo cambia quien aprueba. El sitio sugiere el nombre del archivo.</summary>
    [StringLength(MaterialDto.LargoTitulo)] public string? Titulo { get; set; }
    [Required] public List<IFormFile> Archivos { get; set; } = [];
}

public record AprobarMaterialDto(
    [Required, StringLength(20)] string Tipo,
    [Required, StringLength(MaterialDto.LargoTitulo)] string Titulo,
    int? Anio,
    [StringLength(MaterialDto.LargoCarpeta)] string? Carpeta = null);

public record RechazarMaterialDto([Required, StringLength(MaterialDto.LargoMotivo)] string Motivo);
