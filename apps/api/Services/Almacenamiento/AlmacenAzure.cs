using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

namespace Api.Services.Almacenamiento;

public class AlmacenAzure(BlobContainerClient contenedor) : IAlmacen
{
    public static AlmacenAzure? Crear(IConfiguration seccion)
    {
        var conexion = seccion["ConnectionString"];
        var contenedor = seccion["Contenedor"];
        return string.IsNullOrWhiteSpace(conexion) || string.IsNullOrWhiteSpace(contenedor)
            ? null
            : new AlmacenAzure(new BlobContainerClient(conexion, contenedor));
    }

    public Task GuardarAsync(string clave, Stream contenido, CancellationToken cancellationToken) =>
        contenedor.GetBlobClient(clave).UploadAsync(
            contenido,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = Almacenes.TipoDeContenido(clave) } },
            cancellationToken);

    public async Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken)
    {
        try
        {
            return await contenedor.GetBlobClient(clave).OpenReadAsync(cancellationToken: cancellationToken);
        }
        catch (RequestFailedException error) when (error.Status == StatusCodes.Status404NotFound)
        {
            return null;
        }
    }

    public async Task<long?> ObtenerTamanoAsync(string clave, CancellationToken cancellationToken)
    {
        try
        {
            var propiedades = await contenedor.GetBlobClient(clave).GetPropertiesAsync(cancellationToken: cancellationToken);
            return propiedades.Value.ContentLength;
        }
        catch (RequestFailedException error) when (error.Status == StatusCodes.Status404NotFound)
        {
            return null;
        }
    }

    /// <summary>Solo los publicados tienen un tope de espacio.</summary>
    public Task<long> ObtenerUsoAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <summary>Solo se copia al archivar, y eso pasa en los publicados.</summary>
    public Task CopiarAsync(string clave, string destino, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<string?> CrearEnlaceAsync(string clave, string disposicion, TimeSpan plazo)
    {
        var archivo = contenedor.GetBlobClient(clave);
        // Hace falta la clave de la cuenta en la cadena de conexión.
        if (!archivo.CanGenerateSasUri)
            return Task.FromResult<string?>(null);

        var permiso = new BlobSasBuilder(BlobSasPermissions.Read, DateTimeOffset.UtcNow + plazo)
        {
            ContentDisposition = disposicion,
            ContentType = Almacenes.TipoDeContenido(clave),
            CacheControl = "private, no-store",
        };
        return Task.FromResult<string?>(archivo.GenerateSasUri(permiso).AbsoluteUri);
    }

    public Task BorrarAsync(string clave, CancellationToken cancellationToken) =>
        contenedor.GetBlobClient(clave).DeleteIfExistsAsync(cancellationToken: cancellationToken);
}
