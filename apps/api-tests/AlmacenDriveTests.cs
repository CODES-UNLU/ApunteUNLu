using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Api.Services.Almacenamiento;
using Xunit;

namespace Api.Tests;

public class AlmacenDriveTests
{
    private readonly DriveFalso drive = new();
    private AlmacenDrive Almacen => new(new HttpClient(drive), "id", "secreto", "permiso");

    [Fact]
    public async Task GuardaReemplazaLeeYBorra()
    {
        var almacen = Almacen;
        await almacen.GuardarAsync("a.pdf", Contenido("primero"), default);
        await almacen.GuardarAsync("a.pdf", Contenido("segundo!"), default);
        await almacen.GuardarAsync("b.pdf", Contenido("otro"), default);

        Assert.Equal(8, await almacen.ObtenerTamanoAsync("a.pdf", default));
        using var lector = new StreamReader((await almacen.AbrirAsync("a.pdf", default))!);
        Assert.Equal("segundo!", await lector.ReadToEndAsync());
        // La carpeta se crea una sola vez, y el permiso se renueva una sola vez.
        Assert.Equal(3, drive.Archivos.Count);
        Assert.Equal(1, drive.Permisos);

        await almacen.BorrarAsync("a.pdf", default);
        Assert.Null(await almacen.ObtenerTamanoAsync("a.pdf", default));
        Assert.Null(await almacen.AbrirAsync("a.pdf", default));
        Assert.Equal(4, await almacen.ObtenerTamanoAsync("b.pdf", default));
    }

    [Fact]
    public async Task FallaSiLaCopiaNoEsIgual()
    {
        drive.Danar = true;
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Almacen.GuardarAsync("a.pdf", Contenido("algo"), default));
    }

    [Fact]
    public async Task AvisaSiSeQuitoElPermiso()
    {
        drive.SinPermiso = true;
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Almacen.ObtenerTamanoAsync("a.pdf", default));
        Assert.Contains("invalid_grant", error.Message);
    }

    private static MemoryStream Contenido(string texto) => new(Encoding.UTF8.GetBytes(texto));

    /// <summary>Responde como la API de Google Drive, con los archivos en memoria.</summary>
    private class DriveFalso : HttpMessageHandler
    {
        public Dictionary<string, (string Nombre, byte[]? Bytes)> Archivos { get; } = [];
        public int Permisos { get; private set; }
        public bool Danar { get; set; }
        public bool SinPermiso { get; set; }

        private string subiendo = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelar)
        {
            var url = pedido.RequestUri!;
            if (url.Host == "oauth2.googleapis.com")
            {
                Permisos++;
                return SinPermiso
                    ? Json(new { error = "invalid_grant" }, HttpStatusCode.BadRequest)
                    : Json(new { access_token = "acceso", expires_in = 3599 });
            }
            Assert.Equal("Bearer acceso", pedido.Headers.Authorization!.ToString());

            if (pedido.Method == HttpMethod.Put)
            {
                var bytes = await pedido.Content!.ReadAsByteArrayAsync(cancelar);
                if (Danar)
                    bytes = [.. bytes, 0];
                return Crear(subiendo, bytes);
            }
            if (pedido.Method == HttpMethod.Post)
            {
                var datos = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync(cancelar)).RootElement;
                var nombre = datos.GetProperty("name").GetString()!;
                if (!url.AbsolutePath.StartsWith("/upload/"))
                    return Crear(nombre, null);
                Assert.True(Archivos.ContainsKey(datos.GetProperty("parents")[0].GetString()!));
                subiendo = nombre;
                return new(HttpStatusCode.OK) { Headers = { Location = new Uri("https://www.googleapis.com/sesion") } };
            }

            var id = url.Segments[^1];
            if (pedido.Method == HttpMethod.Delete)
                return new(Archivos.Remove(id) ? HttpStatusCode.NoContent : HttpStatusCode.NotFound);
            if (url.Query == "?alt=media")
                return new(HttpStatusCode.OK) { Content = new ByteArrayContent(Archivos[id].Bytes!) };
            var consulta = Uri.UnescapeDataString(url.Query);
            return Json(new
            {
                files = Archivos.Where(a => consulta.Contains($"name = '{a.Value.Nombre}' and trashed = false"))
                    .Select(a => a.Value.Bytes is { } bytes
                        ? (object)new { id = a.Key, size = bytes.Length.ToString() }
                        : new { id = a.Key }),
            });
        }

        private HttpResponseMessage Crear(string nombre, byte[]? bytes)
        {
            var id = Guid.NewGuid().ToString("N");
            Archivos[id] = (nombre, bytes);
            return Json(new { id, sha256Checksum = bytes is null ? null : Convert.ToHexStringLower(SHA256.HashData(bytes)) });
        }

        private static HttpResponseMessage Json(object datos, HttpStatusCode estado = HttpStatusCode.OK) =>
            new(estado) { Content = new StringContent(JsonSerializer.Serialize(datos), Encoding.UTF8, "application/json") };
    }
}
