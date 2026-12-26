using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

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
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "application/pdf" } },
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

    public Task BorrarAsync(string clave, CancellationToken cancellationToken) =>
        contenedor.GetBlobClient(clave).DeleteIfExistsAsync(cancellationToken: cancellationToken);
}
