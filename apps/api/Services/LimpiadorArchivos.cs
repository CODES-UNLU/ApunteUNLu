using System.Buffers.Binary;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.Filters;
using PdfSharp.Pdf.IO;
using SkiaSharp;

namespace Api.Services;

/// <summary>El archivo no se puede aceptar. El mensaje se le muestra a quien lo subió.</summary>
public class ArchivoInvalidoException(string mensaje) : Exception(mensaje);

/// <param name="Contenido">PDF sin datos ocultos.</param>
public record ArchivoLimpio(byte[] Contenido, int Paginas);

/// <summary>
/// Convierte lo que se sube en un PDF nuevo, sin autor, ubicación ni otros datos ocultos.
/// Ante cualquier duda rechaza el archivo: el sitio promete no guardar nada sin limpiar.
/// </summary>
public class LimpiadorArchivos(ILogger<LimpiadorArchivos> logger)
{
    public const int MaximoPaginas = 300;

    private const int MaximoLado = 2200;
    private const int MaximoLadoMiniatura = 800;
    private const long MaximoPixeles = 60_000_000;
    private const float AnchoPagina = 595; // A4, en puntos.

    /// <summary>De a uno: decodificar fotos y PDF ocupa mucha memoria.</summary>
    private readonly SemaphoreSlim turno = new(1);

    /// <param name="archivos">Un solo PDF, o una o más fotos que pasan a ser las páginas de un PDF.</param>
    public async Task<ArchivoLimpio> LimpiarAsync(IReadOnlyList<byte[]> archivos, CancellationToken cancellationToken)
    {
        await turno.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(() => Limpiar(archivos), cancellationToken);
        }
        finally
        {
            turno.Release();
        }
    }

    /// <summary>La primera página de un PDF que ya está limpio.</summary>
    public async Task<byte[]> ObtenerPrimeraPaginaAsync(byte[] pdf, CancellationToken cancellationToken)
    {
        await turno.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(() => LimpiarPdf(pdf, soloPrimera: true).Contenido, cancellationToken);
        }
        finally
        {
            turno.Release();
        }
    }

    /// <summary>
    /// Comprueba que la miniatura que arma el navegador sea una imagen JPEG chica y le quita los datos ocultos.
    /// No la vuelve a dibujar, para no gastar CPU.
    /// </summary>
    public static byte[] LimpiarMiniatura(byte[] imagen)
    {
        try
        {
            using var datos = SKData.CreateCopy(imagen);
            using var codec = SKCodec.Create(datos);
            if (codec is { EncodedFormat: SKEncodedImageFormat.Jpeg }
                && codec.Info.Width <= MaximoLadoMiniatura && codec.Info.Height <= MaximoLadoMiniatura)
                return LimpiarJpeg(imagen);
        }
        catch (InvalidDataException)
        {
            // Se rechaza abajo.
        }
        throw new ArchivoInvalidoException("La vista previa no es una imagen válida.");
    }

    private ArchivoLimpio Limpiar(IReadOnlyList<byte[]> archivos)
    {
        try
        {
            if (!archivos.Any(EsPdf))
                return UnirFotos(archivos);
            if (archivos.Count > 1)
                throw new ArchivoInvalidoException("Subí un solo PDF, o varias fotos, pero no las dos cosas juntas.");
            return LimpiarPdf(archivos[0]);
        }
        catch (Exception error) when (error is not ArchivoInvalidoException)
        {
            // Solo el tipo: el mensaje podría traer contenido del archivo.
            logger.LogWarning("No se pudo limpiar un archivo: {Tipo}", error.GetType().Name);
            throw new ArchivoInvalidoException(
                "No pudimos borrar los datos ocultos del archivo, así que no lo guardamos. Si es un PDF con contraseña o dañado, guardalo de nuevo como PDF y probá otra vez.");
        }
    }

    private static bool EsPdf(byte[] archivo) => archivo.AsSpan(0, Math.Min(archivo.Length, 1024)).IndexOf("%PDF-"u8) >= 0;

    // ---- Fotos: se decodifican y se vuelven a comprimir, así no queda nada del archivo original. ----

    private static ArchivoLimpio UnirFotos(IReadOnlyList<byte[]> fotos)
    {
        using var salida = new MemoryStream();
        using (var documento = SKDocument.CreatePdf(salida, new SKDocumentPdfMetadata { RasterDpi = 72, EncodingQuality = 85 }))
        {
            foreach (var foto in fotos)
            {
                using var imagen = LeerFoto(foto);
                var alto = AnchoPagina * imagen.Height / imagen.Width;
                using var lienzo = documento.BeginPage(AnchoPagina, alto);
                lienzo.DrawImage(imagen, SKRect.Create(AnchoPagina, alto), new SKSamplingOptions(SKFilterMode.Linear));
                documento.EndPage();
            }
            documento.Close();
        }
        return new ArchivoLimpio(salida.ToArray(), fotos.Count);
    }

    private static SKImage LeerFoto(byte[] foto)
    {
        using var datos = SKData.CreateCopy(foto);
        using var codec = SKCodec.Create(datos)
            ?? throw new ArchivoInvalidoException("Ese tipo de archivo no se acepta. Subí un PDF, Word (.docx), PowerPoint (.pptx), LaTeX o fotos JPG, PNG o WebP.");
        if ((long)codec.Info.Width * codec.Info.Height > MaximoPixeles)
            throw new ArchivoInvalidoException("Una de las fotos es demasiado grande. Achicala y probá de nuevo.");

        using var original = SKBitmap.Decode(codec)
            ?? throw new ArchivoInvalidoException("No pudimos leer una de las fotos. Puede estar dañada.");

        // La orientación está en los datos ocultos que se pierden: hay que aplicarla antes.
        var (ancho, alto) = (original.Width, original.Height);
        var girada = codec.EncodedOrigin >= SKEncodedOrigin.LeftTop;
        var escala = Math.Min(1f, (float)MaximoLado / Math.Max(ancho, alto));
        var info = new SKImageInfo(
            Math.Max(1, (int)((girada ? alto : ancho) * escala)),
            Math.Max(1, (int)((girada ? ancho : alto) * escala)),
            SKColorType.Rgba8888,
            SKAlphaType.Opaque);
        using var superficie = SKSurface.Create(info);
        var lienzo = superficie.Canvas;
        lienzo.Clear(SKColors.White);
        lienzo.Scale(escala);
        lienzo.Concat(Orientar(codec.EncodedOrigin, ancho, alto));
        using var imagen = SKImage.FromBitmap(original);
        lienzo.DrawImage(imagen, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return superficie.Snapshot();
    }

    private static SKMatrix Orientar(SKEncodedOrigin origen, int ancho, int alto) => origen switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, ancho, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, ancho, 0, -1, alto, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, alto, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, alto, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, alto, -1, 0, ancho, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, ancho, 0, 0, 1),
        _ => SKMatrix.Identity,
    };

    // ---- PDF: se pasan las páginas a un documento nuevo y se limpia lo que arrastran. ----

    /// <summary>Datos ocultos, código y versiones previas que puede tener cualquier objeto de un PDF.</summary>
    private static readonly string[] ClavesOcultas =
        ["/Metadata", "/PieceInfo", "/LastModified", "/Thumb", "/AF", "/AA", "/OpenAction", "/JS", "/OPI", "/Alternates",
         "/VP", "/Measure", "/LGIDict", "/B"];

    /// <summary>pdfTeX anota la ruta y el autor de cada PDF que se insertó en el documento.</summary>
    private const string PrefijoPdfTex = "/PTEX.";

    private static bool EsOculta(string clave) =>
        ClavesOcultas.Contains(clave) || clave.StartsWith(PrefijoPdfTex, StringComparison.Ordinal);

    /// <summary>Autor, fechas e identificadores de un comentario.</summary>
    private static readonly string[] ClavesDeComentario =
        ["/T", "/M", "/CreationDate", "/NM", "/RC", "/IRT", "/Popup", "/Parent", "/P", "/Dest",
         "/Subj", "/TU", "/TM", "/V", "/DV", "/Opt"];

    /// <summary>Invisible, oculta o que no se muestra en pantalla: nadie la vería al revisar.</summary>
    private const int MarcasNoVisibles = 1 | 2 | 32;

    /// <summary>Anotaciones que se conservan: lo que se ve en la página y los enlaces.</summary>
    private static readonly HashSet<string> AnotacionesVisibles =
    [
        "/Link", "/Text", "/FreeText", "/Line", "/Square", "/Circle", "/Polygon", "/PolyLine",
        "/Highlight", "/Underline", "/Squiggly", "/StrikeOut", "/Stamp", "/Ink", "/Widget",
    ];

    private static ArchivoLimpio LimpiarPdf(byte[] archivo, bool soloPrimera = false)
    {
        using var origen = PdfReader.Open(new MemoryStream(archivo), PdfDocumentOpenMode.Import);
        if (origen.PageCount == 0)
            throw new ArchivoInvalidoException("El PDF no tiene páginas.");
        if (origen.PageCount > MaximoPaginas)
            throw new ArchivoInvalidoException($"El PDF tiene más de {MaximoPaginas} páginas. Dividilo y subilo en partes.");

        using var limpio = new PdfDocument();
        var paginas = soloPrimera ? 1 : origen.PageCount;
        for (var i = 0; i < paginas; i++)
            LimpiarAnotaciones(limpio.AddPage(origen.Pages[i]));
        foreach (var objeto in limpio.Internals.GetAllObjects())
            LimpiarObjeto(objeto);

        // Sin la hora: ayudaría a saber quién lo subió.
        limpio.Info.CreationDate = DateTime.UtcNow.Date;
        limpio.Info.ModificationDate = DateTime.UtcNow.Date;

        using var salida = new MemoryStream();
        limpio.Save(salida);
        var contenido = salida.ToArray();
        Comprobar(contenido);
        return new ArchivoLimpio(contenido, paginas);
    }

    /// <summary>
    /// Vuelve a abrir el PDF ya guardado y falla si quedó algún dato oculto. Así, un error en la limpieza rechaza el
    /// archivo en lugar de publicarlo.
    /// </summary>
    public static void Comprobar(byte[] contenido)
    {
        using var documento = PdfReader.Open(new MemoryStream(contenido), PdfDocumentOpenMode.Import);
        if (new[] { documento.Info.Author, documento.Info.Title, documento.Info.Subject, documento.Info.Keywords }
            .Any(dato => !string.IsNullOrEmpty(dato)))
            throw new InvalidDataException("Quedaron datos del documento.");

        // La única descripción que puede haber es la que agrega PDFsharp, en el catálogo.
        var catalogo = documento.Internals.Catalog;
        foreach (var objeto in documento.Internals.GetAllObjects())
            if (TieneOcultos(objeto, objeto == catalogo))
                throw new InvalidDataException("Quedaron datos ocultos.");
    }

    private static bool TieneOcultos(PdfItem? objeto, bool esCatalogo = false) => objeto switch
    {
        PdfDictionary diccionario => diccionario.Elements.Any(
            uno => (EsOculta(uno.Key) && !(esCatalogo && uno.Key == "/Metadata")) || TieneOcultos(uno.Value)),
        PdfArray lista => lista.Elements.Any(valor => TieneOcultos(valor)),
        _ => false,
    };

    private static void LimpiarAnotaciones(PdfPage pagina)
    {
        if (pagina.Elements.GetArray("/Annots") is not { } anotaciones)
            return;

        for (var i = anotaciones.Elements.Count - 1; i >= 0; i--)
        {
            var anotacion = anotaciones.Elements.GetDictionary(i);
            var tipo = anotacion?.Elements.GetName("/Subtype") ?? "";
            var accion = anotacion?.Elements.GetDictionary("/A");
            // Un enlace a un archivo local muestra carpetas y nombres de usuario.
            var esEnlaceWeb = accion?.Elements.GetName("/S") == "/URI"
                && Uri.TryCreate(accion.Elements.GetString("/URI"), UriKind.Absolute, out var destino)
                && (destino.Scheme == Uri.UriSchemeHttp || destino.Scheme == Uri.UriSchemeHttps);
            if (anotacion is null
                || !AnotacionesVisibles.Contains(tipo)
                || (anotacion.Elements.GetInteger("/F") & MarcasNoVisibles) != 0
                || (tipo == "/Link" && !esEnlaceWeb))
            {
                anotaciones.Elements.RemoveAt(i);
                continue;
            }
            foreach (var clave in ClavesDeComentario)
                anotacion.Elements.Remove(clave);
            if (!esEnlaceWeb)
                anotacion.Elements.Remove("/A");
            accion?.Elements.Remove("/Next");
        }
    }

    /// <summary>Recorre lo que está adentro del objeto. Las referencias no se siguen: esos objetos se limpian aparte.</summary>
    private static void LimpiarObjeto(PdfItem? objeto)
    {
        switch (objeto)
        {
            case PdfDictionary diccionario:
                foreach (var clave in diccionario.Elements.Keys.Where(EsOculta).ToList())
                    diccionario.Elements.Remove(clave);
                if (diccionario.Stream is not null && diccionario.Elements.GetName("/Subtype") == "/Image")
                    LimpiarImagen(diccionario);
                foreach (var valor in diccionario.Elements.Values.ToList())
                    LimpiarObjeto(valor);
                break;
            case PdfArray lista:
                foreach (var valor in lista.Elements.ToList())
                    LimpiarObjeto(valor);
                break;
        }
    }

    /// <summary>Las fotos dentro de un PDF conservan sus propios datos ocultos, como la ubicación.</summary>
    private static void LimpiarImagen(PdfDictionary imagen)
    {
        var valor = imagen.Elements["/Filter"];
        if (valor is PdfReference referencia)
            valor = referencia.Value;
        List<string> filtros = valor switch
        {
            PdfName nombre => [nombre.Value],
            PdfArray lista => [.. lista.Elements.Select((_, i) => lista.Elements.GetName(i))],
            _ => [],
        };
        if (filtros.Count == 0 || filtros[^1] is not ("/DCTDecode" or "/DCT" or "/JPXDecode"))
            return;

        var contenido = imagen.Stream?.Value ?? throw new InvalidDataException("Imagen vacía.");
        if (filtros.Count > 1)
        {
            foreach (var filtro in filtros.SkipLast(1))
                contenido = Filtering.Decode(contenido, filtro, new FilterParms(null))
                    ?? throw new InvalidDataException("Imagen dañada.");
            imagen.Elements.SetName("/Filter", filtros[^1]);
            imagen.Elements.Remove("/DecodeParms");
        }
        contenido = filtros[^1] == "/JPXDecode" ? LimpiarJpeg2000(contenido) : LimpiarJpeg(contenido);
        imagen.Stream.Value = contenido;
        imagen.Elements.SetInteger("/Length", contenido.Length);
    }

    /// <summary>Quita comentarios y datos de aplicaciones de un JPEG, y todo lo que haya después del final.</summary>
    public static byte[] LimpiarJpeg(byte[] jpeg)
    {
        if (jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != 0xD8)
            throw new InvalidDataException("No es un JPEG.");

        using var salida = new MemoryStream(jpeg.Length);
        salida.Write(jpeg, 0, 2);
        var i = 2;
        while (i + 1 < jpeg.Length)
        {
            if (jpeg[i] != 0xFF)
                throw new InvalidDataException("JPEG dañado.");
            var marca = jpeg[i + 1];
            if (marca == 0xFF)
            {
                i++;
                continue;
            }
            if (marca == 0xD9)
                break;
            if (i + 4 > jpeg.Length)
                throw new InvalidDataException("JPEG dañado.");

            var fin = i + 2 + BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(i + 2));
            if (fin < i + 4 || fin > jpeg.Length)
                throw new InvalidDataException("JPEG dañado.");
            // Hacen falta para ver bien los colores: JFIF (E0), perfil de color (E2) y Adobe (EE).
            var oculto = marca == 0xFE || (marca is >= 0xE0 and <= 0xEF && marca switch
            {
                0xE0 => !Empieza(jpeg, i + 4, "JFIF\0"u8),
                0xE2 => !Empieza(jpeg, i + 4, "ICC_PROFILE\0"u8),
                0xEE => !Empieza(jpeg, i + 4, "Adobe"u8),
                _ => true,
            });

            if (marca == 0xDA)
            {
                // Después de esta marca viene la imagen, hasta la próxima que no sea parte de ella.
                while (fin + 1 < jpeg.Length && (jpeg[fin] != 0xFF || jpeg[fin + 1] is 0 or (>= 0xD0 and <= 0xD7)))
                    fin++;
                if (fin + 1 >= jpeg.Length)
                    fin = jpeg.Length;
            }
            if (!oculto)
                salida.Write(jpeg, i, fin - i);
            i = fin;
        }
        salida.Write([0xFF, 0xD9]);
        return salida.ToArray();
    }

    /// <summary>Quita las cajas de datos libres (XML y propias de aplicaciones) de un JPEG 2000.</summary>
    private static byte[] LimpiarJpeg2000(byte[] imagen)
    {
        // Sin cajas, solo la imagen.
        if (Empieza(imagen, 0, [0xFF, 0x4F]))
            return imagen;

        using var salida = new MemoryStream(imagen.Length);
        var i = 0;
        while (i < imagen.Length)
        {
            if (i + 8 > imagen.Length)
                throw new InvalidDataException("JPEG 2000 dañado.");
            long largo = BinaryPrimitives.ReadUInt32BigEndian(imagen.AsSpan(i));
            if (largo == 0)
                largo = imagen.Length - i;
            else if (largo == 1)
                largo = i + 16 <= imagen.Length ? (long)BinaryPrimitives.ReadUInt64BigEndian(imagen.AsSpan(i + 8)) : 0;
            if (largo < 8 || largo > imagen.Length - i)
                throw new InvalidDataException("JPEG 2000 dañado.");
            if (!Empieza(imagen, i + 4, "xml "u8) && !Empieza(imagen, i + 4, "uuid"u8) && !Empieza(imagen, i + 4, "uinf"u8))
                salida.Write(imagen, i, (int)largo);
            i += (int)largo;
        }
        return salida.ToArray();
    }

    private static bool Empieza(byte[] datos, int desde, ReadOnlySpan<byte> con) =>
        datos.AsSpan(Math.Min(desde, datos.Length)).StartsWith(con);
}
