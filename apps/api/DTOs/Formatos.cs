namespace Api.DTOs;

public static class Formatos
{
    /// <summary>Minúsculas sin tildes, números y guiones, para usar en direcciones.</summary>
    public const string Identificador = "^[a-z0-9]+(-[a-z0-9]+)*$";
}
