namespace Api.Services.Almacenamiento;

/// <summary>Guarda en una carpeta de esta computadora. Solo para desarrollo.</summary>
public class AlmacenCarpeta(string carpeta) : IAlmacen
{
    public async Task GuardarAsync(string clave, Stream contenido, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta(clave))!);
        await using var archivo = File.Create(Ruta(clave));
        await contenido.CopyToAsync(archivo, cancellationToken);
    }

    public Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(File.Exists(Ruta(clave)) ? File.OpenRead(Ruta(clave)) : null);

    public Task<long?> ObtenerTamanoAsync(string clave, CancellationToken cancellationToken) =>
        Task.FromResult<long?>(File.Exists(Ruta(clave)) ? new FileInfo(Ruta(clave)).Length : null);

    public Task<long> ObtenerUsoAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Directory.Exists(carpeta)
            ? new DirectoryInfo(carpeta).EnumerateFiles("*", SearchOption.AllDirectories).Sum(a => a.Length)
            : 0);

    public Task CopiarAsync(string clave, string destino, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta(destino))!);
        File.Copy(Ruta(clave), Ruta(destino), overwrite: true);
        return Task.CompletedTask;
    }

    /// <summary>No hay enlaces: el archivo lo entrega la API.</summary>
    public Task<string?> CrearEnlaceAsync(string clave, string disposicion, TimeSpan plazo) =>
        Task.FromResult<string?>(null);

    public Task BorrarAsync(string clave, CancellationToken cancellationToken)
    {
        if (File.Exists(Ruta(clave)))
            File.Delete(Ruta(clave));
        return Task.CompletedTask;
    }

    private string Ruta(string clave) => Path.Combine(carpeta, clave);
}
