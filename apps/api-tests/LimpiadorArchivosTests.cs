using System.IO.Compression;
using System.Text;
using Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using SkiaSharp;
using Xunit;

namespace Api.Tests;

/// <summary>
/// El sitio promete borrar los datos ocultos. Cada archivo de prueba lleva la marca <c>SECRETO</c> en todos los lugares
/// donde podrían quedar: si aparece en el resultado, hay una fuga.
/// </summary>
public class LimpiadorArchivosTests
{
    private const string Marca = "SECRETO";

    private readonly LimpiadorArchivos limpiador = new(NullLogger<LimpiadorArchivos>.Instance);

    [Fact]
    public async Task BorraLosDatosOcultosDeUnPdf()
    {
        var original = CrearPdf();
        Assert.True(Contiene(original, Marca));

        var limpio = await limpiador.LimpiarAsync([original], default);

        Assert.Equal(1, limpio.Paginas);
        Assert.False(Contiene(limpio.Contenido, Marca));
    }

    [Fact]
    public async Task ConservaLoQueSeVeEnElPdf()
    {
        var limpio = await limpiador.LimpiarAsync([CrearPdf()], default);

        Assert.True(Contiene(limpio.Contenido, "Resumen de la unidad 3"));
        Assert.True(Contiene(limpio.Contenido, "Nota visible"));
        Assert.True(Contiene(limpio.Contenido, "https://example.com"));
    }

    [Fact]
    public void BorraLosDatosOcultosDeLaMiniatura()
    {
        var foto = CrearFoto();
        Assert.True(Contiene(foto, Marca));

        Assert.False(Contiene(LimpiadorArchivos.LimpiarMiniatura(foto), Marca));
    }

    [Fact]
    public void RechazaUnaMiniaturaQueNoEsUnJpegChico()
    {
        using var grande = SKImage.Create(new SKImageInfo(1000, 1000));
        using var chica = SKImage.Create(new SKImageInfo(100, 100));
        byte[][] invalidas =
        [
            [],
            Encoding.UTF8.GetBytes("<svg onload=alert(1)>"),
            chica.Encode(SKEncodedImageFormat.Png, 100).ToArray(),
            grande.Encode(SKEncodedImageFormat.Jpeg, 50).ToArray(),
        ];
        foreach (var invalida in invalidas)
            Assert.Throws<ArchivoInvalidoException>(() => LimpiadorArchivos.LimpiarMiniatura(invalida));
    }

    [Fact]
    public async Task NoGuardaLaHoraDeSubida()
    {
        var limpio = await limpiador.LimpiarAsync([CrearPdf()], default);

        using var documento = PdfReader.Open(new MemoryStream(limpio.Contenido), PdfDocumentOpenMode.Import);
        Assert.Equal(TimeSpan.Zero, documento.Info.CreationDate.ToUniversalTime().TimeOfDay);
        Assert.Equal(TimeSpan.Zero, documento.Info.ModificationDate.ToUniversalTime().TimeOfDay);
    }

    [Fact]
    public async Task BorraLosDatosOcultosDeLasFotosYLasUne()
    {
        var foto = CrearFoto();
        Assert.True(Contiene(foto, Marca));

        var limpio = await limpiador.LimpiarAsync([foto, foto], default);

        Assert.Equal(2, limpio.Paginas);
        Assert.False(Contiene(limpio.Contenido, Marca));
    }

    [Fact]
    public async Task LaMuestraTieneSoloLaPrimeraPagina()
    {
        var entero = await limpiador.LimpiarAsync([CrearFoto(), CrearFoto(), CrearFoto()], default);

        var muestra = await limpiador.ObtenerPrimeraPaginaAsync(entero.Contenido, default);

        using var documento = PdfReader.Open(new MemoryStream(muestra), PdfDocumentOpenMode.Import);
        Assert.Equal(1, documento.PageCount);
        Assert.True(muestra.Length < entero.Contenido.Length);
    }

    [Fact]
    public void LimpiarJpegConservaLaImagen()
    {
        var limpio = LimpiadorArchivos.LimpiarJpeg(CrearFoto());

        Assert.False(Contiene(limpio, Marca));
        using var imagen = SKBitmap.Decode(limpio);
        Assert.Equal((60, 40), (imagen.Width, imagen.Height));
    }

    [Fact]
    public void ElControlFinalRechazaUnPdfSinLimpiar() =>
        Assert.Throws<InvalidDataException>(() => LimpiadorArchivos.Comprobar(CrearPdf()));

    [Fact]
    public async Task RechazaLoQueNoPuedeLimpiar()
    {
        var pdf = CrearPdf();

        await Assert.ThrowsAsync<ArchivoInvalidoException>(() => limpiador.LimpiarAsync([pdf[..400]], default));
        await Assert.ThrowsAsync<ArchivoInvalidoException>(() => limpiador.LimpiarAsync(["hola"u8.ToArray()], default));
        await Assert.ThrowsAsync<ArchivoInvalidoException>(() => limpiador.LimpiarAsync([pdf, CrearFoto()], default));
    }

    private static byte[] CrearFoto()
    {
        using var mapa = new SKBitmap(60, 40);
        mapa.Erase(SKColors.LightGreen);
        var jpeg = mapa.Encode(SKEncodedImageFormat.Jpeg, 90).ToArray();
        return
        [
            .. jpeg[..2],
            .. Segmento(0xE1, "Exif\0\0SECRETO_UBICACION"),
            .. Segmento(0xED, "Photoshop 3.0\0SECRETO_AUTOR"),
            .. Segmento(0xFE, "SECRETO_COMENTARIO"),
            .. jpeg[2..],
            .. "SECRETO_COLA"u8,
        ];
    }

    private static byte[] Segmento(byte marca, string texto)
    {
        var datos = Encoding.Latin1.GetBytes(texto);
        var largo = datos.Length + 2;
        return [0xFF, marca, (byte)(largo >> 8), (byte)largo, .. datos];
    }

    private static byte[] CrearPdf()
    {
        using var comprimida = new MemoryStream();
        using (var zlib = new ZLibStream(comprimida, CompressionLevel.Fastest, leaveOpen: true))
            zlib.Write(CrearFoto());

        byte[][] objetos =
        [
            Texto("<</Type/Catalog/Pages 2 0 R/Metadata 6 0 R/OpenAction<</S/JavaScript/JS(SECRETO_CODIGO)>>/Names<</EmbeddedFiles<</Names[(a)11 0 R]>>>>>>"),
            Texto("<</Type/Pages/Kids[3 0 R]/Count 1>>"),
            Texto("<</Type/Page/Parent 2 0 R/MediaBox[0 0 600 400]/Contents 4 0 R/Resources<</XObject<</I 5 0 R>>/Font<</F 9 0 R>>>>/Metadata 6 0 R/PieceInfo<</X<</Private(SECRETO_PROGRAMA)>>>>/VP[<</Name(SECRETO_LUGAR)>>]/Annots[7 0 R 8 0 R 10 0 R 13 0 R 14 0 R]>>"),
            Flujo("", Texto("q 60 0 0 40 0 0 cm /I Do Q BT /F 24 Tf 200 200 Td (Resumen de la unidad 3) Tj ET")),
            Flujo("/Type/XObject/Subtype/Image/Width 60/Height 40/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter[/FlateDecode/DCTDecode]/PTEX.FileName(/home/SECRETO_CASA/a.pdf)/PTEX.InfoDict 12 0 R/Metadata 6 0 R", comprimida.ToArray()),
            Flujo("/Type/Metadata/Subtype/XML", Texto("<x>SECRETO_XMP</x>")),
            Texto("<</Type/Annot/Subtype/Text/Rect[10 10 30 30]/T(SECRETO_COMENTARISTA)/M(D:2026)/Contents(Nota visible)>>"),
            Texto("<</Type/Annot/Subtype/Link/Rect[40 10 90 30]/A<</S/URI/URI(https://example.com)>>>>"),
            Texto("<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>"),
            Texto("<</Type/Annot/Subtype/FileAttachment/Rect[0 0 9 9]/FS 11 0 R>>"),
            Texto("<</Type/Filespec/F(SECRETO_ADJUNTO.txt)>>"),
            Texto("<</Author(SECRETO_AUTOR)/Creator(SECRETO_PROGRAMA)/Title(SECRETO_TITULO)>>"),
            Texto("<</Type/Annot/Subtype/Text/Rect[10 10 30 30]/F 2/Contents(SECRETO_NOTA_OCULTA)>>"),
            Texto("<</Type/Annot/Subtype/Link/Rect[40 10 90 30]/A<</S/URI/URI(file:///home/SECRETO_CARPETA/x)>>>>"),
        ];

        using var pdf = new MemoryStream();
        void Escribir(string texto) => pdf.Write(Texto(texto));
        var lugares = new List<long>();
        Escribir("%PDF-1.7\n");
        for (var i = 0; i < objetos.Length; i++)
        {
            lugares.Add(pdf.Position);
            Escribir($"{i + 1} 0 obj\n");
            pdf.Write(objetos[i]);
            Escribir("\nendobj\n");
        }
        var tabla = pdf.Position;
        Escribir($"xref\n0 {objetos.Length + 1}\n0000000000 65535 f \n");
        foreach (var lugar in lugares)
            Escribir($"{lugar:D10} 00000 n \n");
        Escribir($"trailer\n<</Size {objetos.Length + 1}/Root 1 0 R/Info 12 0 R>>\nstartxref\n{tabla}\n%%EOF\n");
        return pdf.ToArray();
    }

    private static byte[] Texto(string texto) => Encoding.Latin1.GetBytes(texto);

    private static byte[] Flujo(string claves, byte[] datos) =>
        [.. Texto($"<<{claves}/Length {datos.Length}>>\nstream\n"), .. datos, .. Texto("\nendstream")];

    /// <summary>Busca en los bytes y, si es un PDF, también en los objetos y flujos ya descomprimidos.</summary>
    private static bool Contiene(byte[] archivo, string texto)
    {
        if (EstaEn(archivo, texto))
            return true;
        if (!archivo.AsSpan().StartsWith("%PDF-"u8))
            return false;

        using var documento = PdfReader.Open(new MemoryStream(archivo), PdfDocumentOpenMode.Import);
        return documento.Internals.GetAllObjects().Any(objeto =>
            objeto.ToString()!.Contains(texto)
            || (objeto is PdfDictionary { Stream: { } flujo } && EstaEn(flujo.UnfilteredValue, texto)));
    }

    private static bool EstaEn(byte[] datos, string texto) =>
        datos.AsSpan().IndexOf(Encoding.Latin1.GetBytes(texto)) >= 0
        || datos.AsSpan().IndexOf(Encoding.BigEndianUnicode.GetBytes(texto)) >= 0;
}
