namespace Api.Models;

/// <summary>Sede, centro regional o delegación donde funciona un centro de estudiantes.</summary>
public class Sede
{
    public string Id { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;

    /// <summary>Las inactivas no se muestran. No se borran, para conservar los vínculos.</summary>
    public bool Activa { get; set; } = true;
}
