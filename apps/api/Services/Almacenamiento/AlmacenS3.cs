using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Api.Services.Almacenamiento;

/// <summary>Almacenamiento compatible con S3, como Cloudflare R2.</summary>
public class AlmacenS3(IAmazonS3 cliente, string bucket) : IAlmacen
{
    public static AlmacenS3? Crear(IConfiguration seccion)
    {
        var url = seccion["Url"];
        var bucket = seccion["Bucket"];
        var clave = seccion["AccessKey"];
        var secreto = seccion["SecretKey"];
        if (new[] { url, bucket, clave, secreto }.Any(string.IsNullOrWhiteSpace))
            return null;

        return new AlmacenS3(
            new AmazonS3Client(new BasicAWSCredentials(clave, secreto), new AmazonS3Config
            {
                ServiceURL = url,
                AuthenticationRegion = seccion["Region"] ?? "auto",
                ForcePathStyle = true,
                Timeout = TimeSpan.FromSeconds(30),
                MaxErrorRetry = 2,
                // Las sumas de control que agrega el SDK por defecto son propias de AWS.
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            }),
            bucket!);
    }

    private bool UsaHttps => cliente.Config.ServiceURL.StartsWith("https:", StringComparison.OrdinalIgnoreCase);

    public Task GuardarAsync(string clave, Stream contenido, CancellationToken cancellationToken) =>
        cliente.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = clave,
            InputStream = contenido,
            AutoCloseStream = false,
            ContentType = Almacenes.TipoDeContenido(clave),
            // R2 no admite la firma por partes que usa el SDK. Sin HTTPS, el contenido sí tiene que ir firmado.
            UseChunkEncoding = false,
            DisablePayloadSigning = UsaHttps,
            DisableDefaultChecksumValidation = true,
        }, cancellationToken);

    public async Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken)
    {
        try
        {
            return (await cliente.GetObjectAsync(bucket, clave, cancellationToken)).ResponseStream;
        }
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<long?> ObtenerTamanoAsync(string clave, CancellationToken cancellationToken)
    {
        try
        {
            return (await cliente.GetObjectMetadataAsync(bucket, clave, cancellationToken)).ContentLength;
        }
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<long> ObtenerUsoAsync(CancellationToken cancellationToken)
    {
        var pedido = new ListObjectsV2Request { BucketName = bucket };
        long total = 0;
        while (true)
        {
            var pagina = await cliente.ListObjectsV2Async(pedido, cancellationToken);
            total += pagina.S3Objects?.Sum(o => o.Size ?? 0) ?? 0;
            if (pagina.IsTruncated != true)
                return total;
            pedido.ContinuationToken = pagina.NextContinuationToken;
        }
    }

    public Task CopiarAsync(string clave, string destino, CancellationToken cancellationToken) =>
        cliente.CopyObjectAsync(bucket, clave, bucket, destino, cancellationToken);

    public async Task<string?> CrearEnlaceAsync(string clave, string disposicion, TimeSpan plazo)
    {
        var pedido = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = clave,
            Expires = DateTime.UtcNow + plazo,
            Protocol = UsaHttps ? Protocol.HTTPS : Protocol.HTTP,
        };
        pedido.ResponseHeaderOverrides.ContentType = Almacenes.TipoDeContenido(clave);
        pedido.ResponseHeaderOverrides.ContentDisposition = disposicion;
        pedido.ResponseHeaderOverrides.CacheControl = "private, no-store";
        return await cliente.GetPreSignedURLAsync(pedido);
    }

    public Task BorrarAsync(string clave, CancellationToken cancellationToken) =>
        cliente.DeleteObjectAsync(bucket, clave, cancellationToken);
}
