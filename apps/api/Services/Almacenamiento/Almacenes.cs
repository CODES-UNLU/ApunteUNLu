namespace Api.Services.Almacenamiento;

/// <summary>Un lugar donde guardar archivos. Todos son privados: los archivos se entregan siempre a través de la API.</summary>
public interface IAlmacen
{
    /// <param name="contenido">Tiene que permitir volver al inicio, porque los reintentos lo leen de nuevo.</param>
    Task GuardarAsync(string clave, Stream contenido, CancellationToken cancellationToken);

    /// <summary>Devuelve <c>null</c> si el archivo no está.</summary>
    Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken);

    /// <summary>Devuelve <c>null</c> si el archivo no está.</summary>
    Task<long?> ObtenerTamanoAsync(string clave, CancellationToken cancellationToken);

    /// <summary>No falla si el archivo ya no está.</summary>
    Task BorrarAsync(string clave, CancellationToken cancellationToken);
}

/// <summary>
/// Los almacenamientos que usa la API. Garage no está: el servidor propio busca en R2 lo que se archiva. Ver <c>docs/subida-de-material.md</c>.
/// </summary>
/// <param name="Pendientes">Azure Blob Storage: lo que falta revisar y lo rechazado hasta que se borra.</param>
/// <param name="Publicados">Cloudflare R2: lo aprobado, y la primera página de lo archivado.</param>
public record Almacenes(IAlmacen? Pendientes, IAlmacen? Publicados)
{
    /// <summary>Sin los dos no se puede subir material.</summary>
    public bool Listos => Pendientes is not null && Publicados is not null;

    public static Almacenes Crear(IConfiguration configuracion)
    {
        var seccion = configuracion.GetSection("Almacenamiento");

        // Para desarrollar sin cuentas en la nube.
        var carpeta = seccion["CarpetaLocal"];
        if (!string.IsNullOrWhiteSpace(carpeta))
            return new(
                new AlmacenCarpeta(Path.Combine(carpeta, "pendientes")),
                new AlmacenCarpeta(Path.Combine(carpeta, "publicados")));

        return new(
            AlmacenAzure.Crear(seccion.GetSection("Azure")),
            AlmacenS3.Crear(seccion.GetSection("R2")));
    }
}
