namespace Api.DTOs;

/// <summary>
/// Plan de estudios. Es la respuesta de la API y también el formato del JSON que se carga desde el panel.
/// Todo admite <c>null</c> porque lo controla <see cref="Services.ValidadorPlan"/>, que explica cada error.
/// </summary>
public record PlanDto(
    string? Plan,
    bool? Vigente,
    string? PlanAnterior,
    string? Fuente,
    IReadOnlyList<MateriaPlanDto?>? Materias);

/// <param name="Equivalencias">
/// Códigos del plan anterior. Al cargar, si falta se conservan las que ya tenía la materia; vacío las borra.
/// </param>
/// <param name="AclaracionEquivalencias">Texto. Al cargar, si falta se conserva la que ya tenía; vacío la borra.</param>
/// <param name="Icono">Nombre de un ícono de Lucide. Al cargar, si falta se conserva el que ya tenía.</param>
public record MateriaPlanDto(
    string? Codigo,
    string? Nombre,
    int? Anio,
    int? Cuatrimestre,
    int? HorasSemanales,
    int? HorasTotales,
    IReadOnlyList<string>? Correlativas,
    string? Requisito,
    bool? CodigoInterno,
    IReadOnlyList<string>? Equivalencias,
    string? AclaracionEquivalencias,
    string? Icono = null);
