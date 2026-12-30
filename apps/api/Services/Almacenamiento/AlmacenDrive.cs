using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace Api.Services.Almacenamiento;

/// <summary>
/// Google Drive de quien mantiene el proyecto, para lo archivado. Usa el permiso <c>drive.file</c>: la API solo ve los
/// archivos que creó ella, no el resto de la cuenta. Lo usa solo <see cref="TareasMaterial"/>, de a un archivo.
/// </summary>
public class AlmacenDrive(HttpClient cliente, string clientId, string clientSecret, string refreshToken) : IAlmacen
{
    private const string Api = "https://www.googleapis.com/drive/v3/files";
    private const string Subida = "https://www.googleapis.com/upload/drive/v3/files";
    private const string Carpeta = "Apuntes archivados";
    private const string TipoCarpeta = "application/vnd.google-apps.folder";

    private string? acceso;
    private DateTimeOffset accesoVence;

    public static AlmacenDrive? Crear(IConfiguration seccion)
    {
        var id = seccion["ClientId"];
        var secreto = seccion["ClientSecret"];
        var permiso = seccion["RefreshToken"];
        return new[] { id, secreto, permiso }.Any(string.IsNullOrWhiteSpace)
            ? null
            : new AlmacenDrive(new HttpClient { Timeout = TimeSpan.FromMinutes(5) }, id!, secreto!, permiso!);
    }

    /// <summary>Drive acepta nombres repetidos, así que primero quita la copia anterior. Comprueba que llegó igual.</summary>
    public async Task GuardarAsync(string clave, Stream contenido, CancellationToken cancellationToken)
    {
        await BorrarAsync(clave, cancellationToken);

        using var memoria = new MemoryStream();
        await contenido.CopyToAsync(memoria, cancellationToken);
        var bytes = memoria.ToArray();
        var tipo = Almacenes.TipoDeContenido(clave);

        using var pedido = new HttpRequestMessage(HttpMethod.Post, $"{Subida}?uploadType=resumable&fields=id,sha256Checksum")
        {
            Content = JsonContent.Create(new
            {
                name = clave,
                mimeType = tipo,
                parents = new[] { await ObtenerCarpetaAsync(cancellationToken) },
            }),
        };
        pedido.Headers.Add("X-Upload-Content-Type", tipo);
        pedido.Headers.Add("X-Upload-Content-Length", bytes.Length.ToString());
        using var inicio = await EnviarAsync(pedido, cancellationToken);
        var destino = inicio.Headers.Location
            ?? throw new InvalidOperationException("Google Drive no indicó dónde subir el archivo.");

        using var envio = new HttpRequestMessage(HttpMethod.Put, destino) { Content = new ByteArrayContent(bytes) };
        envio.Content.Headers.ContentType = new MediaTypeHeaderValue(tipo);
        using var respuesta = await EnviarAsync(envio, cancellationToken);
        var creado = await respuesta.Content.ReadFromJsonAsync<Archivo>(cancellationToken);
        if (creado?.Sha256Checksum != Convert.ToHexStringLower(SHA256.HashData(bytes)))
            throw new InvalidOperationException("La copia de Google Drive no es igual al archivo.");
    }

    public async Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken)
    {
        if ((await BuscarAsync(clave, cancellationToken)).FirstOrDefault() is not { } archivo)
            return null;
        using var pedido = new HttpRequestMessage(HttpMethod.Get, $"{Api}/{archivo.Id}?alt=media");
        var respuesta = await EnviarAsync(pedido, cancellationToken);
        return await respuesta.Content.ReadAsStreamAsync(cancellationToken);
    }

    public async Task<long?> ObtenerTamanoAsync(string clave, CancellationToken cancellationToken) =>
        (await BuscarAsync(clave, cancellationToken)).FirstOrDefault()?.Size;

    /// <summary>Definitivo, sin pasar por la papelera.</summary>
    public async Task BorrarAsync(string clave, CancellationToken cancellationToken)
    {
        foreach (var archivo in await BuscarAsync(clave, cancellationToken))
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Delete, $"{Api}/{archivo.Id}");
            using var respuesta = await EnviarAsync(pedido, cancellationToken, HttpStatusCode.NotFound);
        }
    }

    /// <summary>Solo los publicados tienen un tope de espacio.</summary>
    public Task<long> ObtenerUsoAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <summary>Lo archivado no se lee desde Drive: primero vuelve a los publicados.</summary>
    public Task<string?> CrearEnlaceAsync(string clave, string disposicion, TimeSpan plazo) =>
        Task.FromResult<string?>(null);

    private async Task<string> ObtenerCarpetaAsync(CancellationToken cancellationToken)
    {
        if ((await BuscarAsync(Carpeta, cancellationToken)).FirstOrDefault() is { } carpeta)
            return carpeta.Id;
        using var pedido = new HttpRequestMessage(HttpMethod.Post, $"{Api}?fields=id")
        {
            Content = JsonContent.Create(new { name = Carpeta, mimeType = TipoCarpeta }),
        };
        using var respuesta = await EnviarAsync(pedido, cancellationToken);
        return (await respuesta.Content.ReadFromJsonAsync<Archivo>(cancellationToken))!.Id;
    }

    /// <param name="nombre">Lo pone siempre la API, así que no hace falta escapar comillas.</param>
    private async Task<List<Archivo>> BuscarAsync(string nombre, CancellationToken cancellationToken)
    {
        var consulta = Uri.EscapeDataString($"name = '{nombre}' and trashed = false");
        using var pedido = new HttpRequestMessage(HttpMethod.Get, $"{Api}?q={consulta}&fields=files(id,size)");
        using var respuesta = await EnviarAsync(pedido, cancellationToken);
        return (await respuesta.Content.ReadFromJsonAsync<Listado>(cancellationToken))?.Files ?? [];
    }

    private async Task<HttpResponseMessage> EnviarAsync(
        HttpRequestMessage pedido, CancellationToken cancellationToken, HttpStatusCode? tambienVale = null)
    {
        pedido.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", await ObtenerAccesoAsync(cancellationToken));
        var respuesta = await cliente.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (respuesta.IsSuccessStatusCode || respuesta.StatusCode == tambienVale)
            return respuesta;
        using (respuesta)
        {
            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                acceso = null;
            throw new HttpRequestException(
                $"Google Drive respondió {(int)respuesta.StatusCode}: {await respuesta.Content.ReadAsStringAsync(cancellationToken)}",
                null, respuesta.StatusCode);
        }
    }

    private async Task<string> ObtenerAccesoAsync(CancellationToken cancellationToken)
    {
        if (acceso is not null && DateTimeOffset.UtcNow < accesoVence)
            return acceso;

        using var respuesta = await cliente.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["refresh_token"] = refreshToken,
            }),
            cancellationToken);
        // El error trae solo el motivo, como «invalid_grant» si venció o se quitó el permiso.
        if (!respuesta.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Google no renovó el permiso de Drive: {await respuesta.Content.ReadAsStringAsync(cancellationToken)}",
                null, respuesta.StatusCode);
        var permiso = (await respuesta.Content.ReadFromJsonAsync<Permiso>(cancellationToken))!;
        accesoVence = DateTimeOffset.UtcNow.AddSeconds(permiso.Segundos - 300);
        return acceso = permiso.Acceso;
    }

    /// <param name="Size">Drive lo manda como texto.</param>
    private record Archivo(
        string Id, [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? Size, string? Sha256Checksum);

    private record Listado(List<Archivo> Files);

    private record Permiso(
        [property: JsonPropertyName("access_token")] string Acceso,
        [property: JsonPropertyName("expires_in")] int Segundos);
}
