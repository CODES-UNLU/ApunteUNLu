using Microsoft.Net.Http.Headers;

namespace Api.Services.Almacenamiento;

/// <summary>Un lugar donde guardar archivos. Todos son privados: la API controla el permiso y entrega un enlace que vence.</summary>
public interface IAlmacen
{
    /// <param name="contenido">Tiene que permitir volver al inicio, porque los reintentos lo leen de nuevo.</param>
    Task GuardarAsync(string clave, Stream contenido, CancellationToken cancellationToken);

    /// <summary>Devuelve <c>null</c> si el archivo no está.</summary>
    Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken);

    /// <summary>Devuelve <c>null</c> si el archivo no está.</summary>
    Task<long?> ObtenerTamanoAsync(string clave, CancellationToken cancellationToken);

    /// <summary>Lo que ocupan todos los archivos, en bytes.</summary>
    Task<long> ObtenerUsoAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Enlace para leer el archivo directo del almacenamiento, sin gastar la salida de datos de la API.
    /// Devuelve <c>null</c> si el almacenamiento no puede crearlos.
    /// </summary>
    Task<string?> CrearEnlaceAsync(string clave, string disposicion, TimeSpan plazo);

    /// <summary>No falla si el archivo ya no está.</summary>
    Task BorrarAsync(string clave, CancellationToken cancellationToken);
}

/// <summary>
/// Los almacenamientos que usa la API. Ver <c>docs/subida-de-material.md</c>.
/// </summary>
/// <param name="Pendientes">Azure Blob Storage: lo que falta revisar y lo rechazado hasta que se borra.</param>
/// <param name="Publicados">Cloudflare R2: lo aprobado, sus miniaturas y la primera página de lo archivado.</param>
/// <param name="Archivo">Google Drive: lo archivado, completo. Si falta, no se archiva nada.</param>
public record Almacenes(IAlmacen? Pendientes, IAlmacen? Publicados, IAlmacen? Archivo)
{
    /// <summary>Todo es PDF, salvo las miniaturas.</summary>
    public static string TipoDeContenido(string clave) =>
        clave.EndsWith(".jpg", StringComparison.Ordinal) ? "image/jpeg" : "application/pdf";

    /// <summary>Encabezado para ver el PDF en el navegador y que, al descargarlo, se llame como el material.</summary>
    public static string Disposicion(string? titulo, bool primeraPagina)
    {
        // Lo que no aceptan los nombres de archivo de Windows, que es el más estricto.
        var nombre = string.Concat((titulo ?? "").Select(letra =>
            char.IsControl(letra) || "<>:\"/\\|?*".Contains(letra) ? ' ' : letra));
        nombre = string.Join(' ', nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim('.', ' ');
        if (nombre.Length == 0)
            nombre = "apuntes";
        var disposicion = new ContentDispositionHeaderValue("inline");
        disposicion.SetHttpFileName($"{nombre}{(primeraPagina ? " (primera página)" : "")}.pdf");
        return disposicion.ToString();
    }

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
                new AlmacenCarpeta(Path.Combine(carpeta, "publicados")),
                new AlmacenCarpeta(Path.Combine(carpeta, "archivados")));

        return new(
            AlmacenAzure.Crear(seccion.GetSection("Azure")),
            AlmacenS3.Crear(seccion.GetSection("R2")),
            AlmacenDrive.Crear(seccion.GetSection("Drive")));
    }
}
