using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

/// <summary>Material publicado. No dice quién lo subió.</summary>
/// <param name="MateriaCodigo">Puede ser el de una materia equivalente a la que se consultó.</param>
/// <param name="Archivado">Solo se puede abrir la primera página. El resto hay que pedirlo.</param>
/// <param name="Pedido">El usuario ya lo pidió.</param>
/// <param name="Visitas">Cuántas veces se abrió, hasta una por persona y por día.</param>
/// <param name="Miniatura">Enlace que vence a la imagen de la primera página. Vacío si no tiene.</param>
public record MaterialDto(
    Guid Id, string Tipo, string Titulo, int? Anio, int Paginas, long Tamano, string MateriaCodigo,
    bool Archivado, bool Pedido, int Visitas, string? Miniatura = null)
{
    public const int LargoTitulo = 120;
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
/// <param name="DecididoPor">Solo lo recibe la administración general.</param>
/// <param name="SePuedeRevertir">Un rechazo deja de poder revertirse cuando se borra el archivo.</param>
/// <param name="FaltaMiniatura">Está publicado sin miniatura y se la puede crear.</param>
public record MaterialEnRevisionDto(
    Guid Id, string CarreraId, string Carrera, string PlanNumero, string MateriaCodigo, string? Materia,
    int Paginas, long Tamano, DateTimeOffset SubidoEn, string Estado,
    string? Tipo, string? Titulo, int? Anio, string? MotivoRechazo,
    DateTimeOffset? DecididoEn, string? DecididoPor, bool SePuedeRevertir, bool TieneArchivo,
    bool FaltaMiniatura);

public class SubirMaterialDto
{
    [Required, StringLength(64)] public string CarreraId { get; set; } = string.Empty;
    [Required, StringLength(20)] public string PlanNumero { get; set; } = string.Empty;
    [Required, StringLength(20)] public string MateriaCodigo { get; set; } = string.Empty;
    [Required] public List<IFormFile> Archivos { get; set; } = [];
}

public record AprobarMaterialDto(
    [Required, StringLength(20)] string Tipo,
    [Required, StringLength(MaterialDto.LargoTitulo)] string Titulo,
    int? Anio);

public record RechazarMaterialDto([Required, StringLength(MaterialDto.LargoMotivo)] string Motivo);
