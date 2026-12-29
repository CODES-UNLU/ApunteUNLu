using Api.Services.Almacenamiento;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Api.Tests;

public class AlmacenesTests
{
    [Theory]
    [InlineData("Resumen de la unidad 3", false, "Resumen de la unidad 3.pdf")]
    [InlineData("Análisis «ñandú»", true, "Análisis «ñandú» (primera página).pdf")]
    [InlineData("a/b\\c\"d\r\nX: y", false, "a b c d X y.pdf")]
    [InlineData("../..", false, "apuntes.pdf")]
    [InlineData(null, false, "apuntes.pdf")]
    public void ElArchivoSeLlamaComoElMaterial(string? titulo, bool primeraPagina, string esperado)
    {
        var encabezado = Almacenes.Disposicion(titulo, primeraPagina);

        Assert.All(encabezado, letra => Assert.InRange(letra, ' ', '~'));
        var leido = ContentDispositionHeaderValue.Parse(encabezado);
        Assert.Equal("inline", leido.DispositionType.Value);
        Assert.Equal(esperado, leido.FileNameStar.Value);
    }
}
