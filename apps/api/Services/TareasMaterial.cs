using Api.Controllers;
using Api.Data;
using Api.Models;
using Api.Services.Almacenamiento;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

/// <summary>
/// Deja cada archivo en el almacenamiento que le corresponde según su estado. Decidir sobre un material solo cambia
/// la base; esto lo lleva a los archivos, y si algo falla lo vuelve a intentar en la próxima vuelta.
/// Nunca borra una copia sin comprobar antes que hay otra, salvo lo rechazado que cumplió su plazo.
/// </summary>
public class TareasMaterial(
    IServiceScopeFactory alcances, Almacenes almacenes, LimpiadorArchivos limpiador, ILogger<TareasMaterial> logger)
    : BackgroundService
{
    /// <summary>Tiempo para revertir un rechazo. Después se borra el archivo.</summary>
    public static readonly TimeSpan PlazoRechazados = TimeSpan.FromDays(30);

    /// <summary>Si nadie lo abre en este tiempo, el archivo se archiva y en el sitio queda la primera página.</summary>
    public static readonly TimeSpan PlazoSinLecturas = TimeSpan.FromDays(365);

    /// <summary>R2 regala 10 GB y cobra lo que se pase, sin forma de cortarlo desde Cloudflare. Queda un margen.</summary>
    public const long TopePublicados = 9_500_000_000;

    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(10);
    private const int PorVuelta = 200;

    private readonly SemaphoreSlim aviso = new(0, 1);

    /// <summary>Pide una vuelta ahora, sin esperar el intervalo.</summary>
    public void Avisar()
    {
        try
        {
            aviso.Release();
        }
        catch (SemaphoreFullException)
        {
            // Ya había una pedida.
        }
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!almacenes.Listos)
        {
            logger.LogWarning("Falta configurar Almacenamiento: no se puede subir material.");
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await OrdenarAsync(cancellationToken);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                logger.LogError(error, "Falló la tarea de archivos. Se reintenta en la próxima vuelta.");
            }
            await aviso.WaitAsync(Intervalo, cancellationToken);
        }
    }

    private async Task OrdenarAsync(CancellationToken cancellationToken)
    {
        using var alcance = alcances.CreateScope();
        var dbContext = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
        var ahora = DateTimeOffset.UtcNow;
        var sinLecturas = ahora - PlazoSinLecturas;
        // El margen evita borrar algo que alguien está revirtiendo en el último momento.
        var vencidos = ahora - PlazoRechazados - TimeSpan.FromHours(1);

        var materiales = await dbContext.Materiales
            .AsNoTracking()
            .Where(m =>
                (m.Estado == EstadosMaterial.Aprobado && (
                    m.EnPendientes
                    || (!m.EnPublicados && !m.EnArchivo)
                    || (m.EnPublicados && m.EnArchivo)
                    // Con una sola página, la muestra sería el archivo entero. Y uno más grande no se podría devolver.
                    || (m.EnPublicados && m.UltimaLectura < sinLecturas
                        && m.Paginas > 1 && m.Tamano <= MaterialController.MaximoBytes)))
                || (m.Estado != EstadosMaterial.Aprobado && (m.EnPublicados || m.TieneMiniatura))
                || (m.Estado == EstadosMaterial.Rechazado && m.DecididoEn < vencidos
                    && (m.EnPendientes || m.HashOriginal != null)))
            // Al azar, para que unos pocos que fallan siempre no frenen al resto.
            .OrderBy(m => EF.Functions.Random())
            .Take(PorVuelta)
            .ToListAsync(cancellationToken);

        foreach (var material in materiales)
        {
            try
            {
                if (material.Estado != EstadosMaterial.Aprobado && material.TieneMiniatura)
                    await QuitarMiniatura(dbContext, material, cancellationToken);

                if (material.Estado == EstadosMaterial.Aprobado)
                    await UbicarAprobado(dbContext, material, sinLecturas, cancellationToken);
                else if (material.Estado == EstadosMaterial.Rechazado && material.DecididoEn < vencidos)
                    await BorrarRechazado(dbContext, material, cancellationToken);
                else
                    await UbicarSinPublicar(dbContext, material, cancellationToken);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                logger.LogError(error, "No se pudo ordenar el archivo {Id}. Se reintenta en la próxima vuelta.", material.Id);
            }
        }
    }

    private async Task UbicarAprobado(
        AppDbContext dbContext, Material material, DateTimeOffset sinLecturas, CancellationToken cancellationToken)
    {
        if (!material.EnPublicados && !material.EnArchivo)
            await Copiar(dbContext, material, almacenes.Publicados!, cancellationToken);
        if (material.EnPendientes)
            await Quitar(dbContext, material, almacenes.Pendientes!, almacenes.Publicados!, cancellationToken);

        if (material.EnPublicados && material.UltimaLectura < sinLecturas)
            await Archivar(dbContext, material, sinLecturas, cancellationToken);
        else if (material.EnPublicados && material.EnArchivo)
            await QuitarDelArchivo(dbContext, material, cancellationToken);
    }

    /// <summary>
    /// Deja el archivo en la carpeta <c>archivar</c> de R2, donde lo busca el servidor propio, y publica solo la
    /// primera página.
    /// </summary>
    private async Task Archivar(
        AppDbContext dbContext, Material material, DateTimeOffset sinLecturas, CancellationToken cancellationToken)
    {
        var publicados = almacenes.Publicados!;
        if (!material.EnArchivo)
        {
            using var archivo = await LeerAsync(material, cancellationToken);
            var muestra = await limpiador.ObtenerPrimeraPaginaAsync(archivo.ToArray(), cancellationToken);
            await publicados.GuardarAsync(ClaveMuestra(material.Id), new MemoryStream(muestra), cancellationToken);
            await publicados.CopiarAsync(Clave(material.Id), ClaveArchivar(material.Id), cancellationToken);
            if (await publicados.ObtenerTamanoAsync(ClaveArchivar(material.Id), cancellationToken) != material.Tamano)
                throw new InvalidOperationException("No se pudo comprobar la copia para archivar.");

            // Pudo cambiar mientras se copiaba: si alguien lo abrió o lo revirtió, ya no se archiva.
            var marcados = await dbContext.Materiales
                .Where(m => m.Id == material.Id && m.Estado == EstadosMaterial.Aprobado && m.UltimaLectura < sinLecturas)
                .ExecuteUpdateAsync(m => m.SetProperty(x => x.EnArchivo, true), cancellationToken);
            if (marcados == 0)
            {
                await QuitarDelArchivo(dbContext, material, cancellationToken);
                return;
            }
        }
        await publicados.BorrarAsync(Clave(material.Id), cancellationToken);
        await Marcar(dbContext, material, publicados, false, cancellationToken);
    }

    /// <summary>El archivo completo volvió a los publicados: la muestra y la copia para archivar sobran.</summary>
    private async Task QuitarDelArchivo(AppDbContext dbContext, Material material, CancellationToken cancellationToken)
    {
        await almacenes.Publicados!.BorrarAsync(ClaveMuestra(material.Id), cancellationToken);
        await almacenes.Publicados.BorrarAsync(ClaveArchivar(material.Id), cancellationToken);
        await dbContext.Materiales
            .Where(m => m.Id == material.Id)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.EnArchivo, false), cancellationToken);
    }

    /// <summary>Solo tiene miniatura lo aprobado. Lo archivado la conserva: es de la página que se sigue viendo.</summary>
    private async Task QuitarMiniatura(AppDbContext dbContext, Material material, CancellationToken cancellationToken)
    {
        await almacenes.Publicados!.BorrarAsync(ClaveMiniatura(material.Id), cancellationToken);
        await dbContext.Materiales
            .Where(m => m.Id == material.Id && m.Estado != EstadosMaterial.Aprobado)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.TieneMiniatura, false), cancellationToken);
    }

    /// <summary>Una decisión revertida devuelve el archivo a los pendientes.</summary>
    private async Task UbicarSinPublicar(AppDbContext dbContext, Material material, CancellationToken cancellationToken)
    {
        if (!material.EnPendientes)
            await Copiar(dbContext, material, almacenes.Pendientes!, cancellationToken);
        if (material.EnPublicados)
            await Quitar(dbContext, material, almacenes.Publicados!, almacenes.Pendientes!, cancellationToken);
    }

    /// <summary>
    /// Queda el registro, para que quien lo subió vea el motivo, pero no el archivo ni su título, que puede tener datos
    /// personales.
    /// </summary>
    private async Task BorrarRechazado(AppDbContext dbContext, Material material, CancellationToken cancellationToken)
    {
        foreach (var almacen in new[] { almacenes.Pendientes, almacenes.Publicados })
            if (almacen is not null)
                await almacen.BorrarAsync(Clave(material.Id), cancellationToken);

        await dbContext.Materiales
            .Where(m => m.Id == material.Id)
            .ExecuteUpdateAsync(m => m
                .SetProperty(x => x.EnPendientes, false)
                .SetProperty(x => x.EnPublicados, false)
                .SetProperty(x => x.Titulo, (string?)null)
                .SetProperty(x => x.Carpeta, (string?)null)
                .SetProperty(x => x.HashOriginal, (string?)null)
                .SetProperty(x => x.HashArchivo, (string?)null), cancellationToken);
    }

    private async Task Copiar(
        AppDbContext dbContext, Material material, IAlmacen destino, CancellationToken cancellationToken)
    {
        using var copia = await LeerAsync(material, cancellationToken);
        await destino.GuardarAsync(Clave(material.Id), copia, cancellationToken);
        await Marcar(dbContext, material, destino, true, cancellationToken);
    }

    private async Task<MemoryStream> LeerAsync(Material material, CancellationToken cancellationToken)
    {
        await using var origen = await AbrirAsync(material, cancellationToken)
            ?? throw new InvalidOperationException("El archivo no está en ningún almacenamiento.");
        var copia = new MemoryStream((int)material.Tamano);
        await origen.CopyToAsync(copia, cancellationToken);
        if (copia.Length != material.Tamano)
            throw new InvalidOperationException("El archivo está incompleto.");
        copia.Position = 0;
        return copia;
    }

    private async Task Quitar(
        AppDbContext dbContext, Material material, IAlmacen de, IAlmacen otraCopia, CancellationToken cancellationToken)
    {
        if (await otraCopia.ObtenerTamanoAsync(Clave(material.Id), cancellationToken) != material.Tamano)
        {
            // La otra copia se perdió: se marca para volver a hacerla y no se borra nada.
            await Marcar(dbContext, material, otraCopia, false, cancellationToken);
            throw new InvalidOperationException("Falta la otra copia del archivo.");
        }
        await de.BorrarAsync(Clave(material.Id), cancellationToken);
        await Marcar(dbContext, material, de, false, cancellationToken);
    }

    private async Task Marcar(
        AppDbContext dbContext, Material material, IAlmacen almacen, bool esta, CancellationToken cancellationToken)
    {
        var fila = dbContext.Materiales.Where(m => m.Id == material.Id);
        if (almacen == almacenes.Pendientes)
        {
            material.EnPendientes = esta;
            await fila.ExecuteUpdateAsync(m => m.SetProperty(x => x.EnPendientes, esta), cancellationToken);
        }
        else
        {
            material.EnPublicados = esta;
            await fila.ExecuteUpdateAsync(m => m.SetProperty(x => x.EnPublicados, esta), cancellationToken);
        }
    }

    /// <summary>
    /// Indica si entra un archivo más en los publicados. Mide lo que hay de verdad en el almacenamiento, así cuenta
    /// también las muestras y lo que espera que se lo lleve el servidor propio.
    /// </summary>
    public async Task<bool> HayLugarAsync(AppDbContext dbContext, long tamano, CancellationToken cancellationToken)
    {
        // Primero lo aprobado que todavía no se copió: si se copia mientras tanto, se cuenta dos veces y no ninguna.
        var enCamino = await dbContext.Materiales
            .Where(m => m.Estado == EstadosMaterial.Aprobado && !m.EnPublicados && !m.EnArchivo)
            .SumAsync(m => m.Tamano, cancellationToken);
        return await almacenes.Publicados!.ObtenerUsoAsync(cancellationToken) + enCamino + tamano <= TopePublicados;
    }

    public static string Clave(Guid id) => $"{id:N}.pdf";

    /// <summary>La primera página de lo archivado.</summary>
    public static string ClaveMuestra(Guid id) => $"muestras/{id:N}.pdf";

    /// <summary>Imagen de la primera página, para los listados.</summary>
    public static string ClaveMiniatura(Guid id) => $"miniaturas/{id:N}.jpg";

    /// <summary>De esta carpeta se lo lleva el servidor propio. Ver <c>docs/subida-de-material.md</c>.</summary>
    private static string ClaveArchivar(Guid id) => $"archivar/{id:N}.pdf";

    /// <summary>
    /// Dónde está lo que se puede leer de un material: el archivo o, si está archivado, su primera página.
    /// Si un almacenamiento no responde, prueba con el siguiente.
    /// </summary>
    public async Task<(IAlmacen Almacen, string Clave)?> UbicarAsync(Material material, CancellationToken cancellationToken)
    {
        (IAlmacen? Almacen, string Clave)[] lugares = material.EnArchivo && !material.EnPublicados
            ? [(almacenes.Publicados, ClaveMuestra(material.Id))]
            : [
                (material.EnPublicados ? almacenes.Publicados : null, Clave(material.Id)),
                (material.EnPendientes ? almacenes.Pendientes : null, Clave(material.Id)),
            ];
        foreach (var (almacen, clave) in lugares)
        {
            if (almacen is null)
                continue;
            try
            {
                if (await almacen.ObtenerTamanoAsync(clave, cancellationToken) is not null)
                    return (almacen, clave);
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogError(error, "No se pudo buscar el archivo {Id} en {Almacen}.", material.Id, almacen.GetType().Name);
            }
        }
        return null;
    }

    /// <summary>Abre el archivo desde donde esté. Si un almacenamiento no responde, prueba con el siguiente.</summary>
    public async Task<Stream?> AbrirAsync(Material material, CancellationToken cancellationToken)
    {
        var lugares = new[]
        {
            material.EnPublicados ? almacenes.Publicados : null,
            material.EnPendientes ? almacenes.Pendientes : null,
        };
        foreach (var almacen in lugares)
        {
            if (almacen is null)
                continue;
            try
            {
                if (await almacen.AbrirAsync(Clave(material.Id), cancellationToken) is { } archivo)
                    return archivo;
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogError(error, "No se pudo leer el archivo {Id} de {Almacen}.", material.Id, almacen.GetType().Name);
            }
        }
        return null;
    }
}
