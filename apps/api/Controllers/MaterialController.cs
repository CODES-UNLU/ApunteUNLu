using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Api.Data;
using Api.DTOs;
using Api.Models;
using Api.Services;
using Api.Services.Almacenamiento;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;

namespace Api.Controllers;

/// <summary>
/// Subida, revisión y lectura del material. Revisan los miembros de los centros a cargo de la carrera y los
/// administradores generales, que además pueden revertir. El circuito está en <c>docs/subida-de-material.md</c>.
/// </summary>
[ApiController]
[Authorize]
[Route("api/material")]
public class MaterialController(
    AppDbContext dbContext, Almacenes almacenes, LimpiadorArchivos limpiador, TareasMaterial tareas,
    IMemoryCache cache, ILogger<MaterialController> logger) : ControllerBase
{
    /// <summary>Menos que los 30 MB que acepta IIS por defecto en Azure, contando el resto del formulario.</summary>
    public const int MaximoBytes = 25 * 1024 * 1024;
    private const int MaximoPedido = MaximoBytes + 1024 * 1024;
    private const int MaximoFotos = 40;
    private const int MaximoPendientes = 20;
    private const int PorPagina = 100;
    private const int RegistroPorPagina = 30;
    private const int MaximoMiniatura = 100 * 1024;

    /// <summary>Alcanza para que baje con una conexión lenta. Quien tenga el enlace puede leerlo hasta que venza.</summary>
    private static readonly TimeSpan PlazoEnlace = TimeSpan.FromMinutes(5);

    /// <summary>Más largo, porque cada miniatura se pide recién cuando aparece en la pantalla.</summary>
    private static readonly TimeSpan PlazoMiniatura = TimeSpan.FromHours(1);

    private Guid UsuarioId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool EsAdministrador => User.IsInRole(Roles.Administrador);

    /// <summary>Material aprobado de una materia y de sus equivalentes, primero el más reciente.</summary>
    [HttpGet]
    [EnableRateLimiting(LimiteAperturas.PoliticaListados)]
    public async Task<List<MaterialDto>> Listar(
        [FromQuery] string carreraId, [FromQuery] string codigo, CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var servibles = await CodigosServiblesAsync(carreraId, codigo, cancellationToken);

        var materiales = await dbContext.Materiales
            .Where(m => m.Estado == EstadosMaterial.Aprobado
                && m.CarreraId == carreraId
                && servibles.Contains(m.MateriaCodigo)
                && m.Carrera.Activa
                && m.Carrera.Centros.Any(c => c.Activo))
            .OrderByDescending(m => m.Anio ?? 0)
            .ThenByDescending(m => m.DecididoEn)
            .Select(m => new
            {
                m.TieneMiniatura,
                Datos = new MaterialDto(m.Id, m.Tipo!, m.Titulo!, m.Anio, m.Carpeta, m.Paginas, m.Tamano,
                    m.PlanNumero, m.MateriaCodigo, m.EnArchivo && !m.EnPublicados,
                    m.Pedidos.Any(p => p.UsuarioId == usuarioId), m.Visitas, null),
            })
            .ToListAsync(cancellationToken);

        // Los enlaces se firman acá, sin consultar a R2.
        var listado = new List<MaterialDto>(materiales.Count);
        foreach (var material in materiales)
            listado.Add(material.TieneMiniatura
                ? material.Datos with { Miniatura = await EnlazarMiniatura(material.Datos.Id, cancellationToken) }
                : material.Datos);
        return listado;
    }

    /// <summary>
    /// Carpetas ya usadas en lo publicado de una materia y sus equivalentes, para sugerirlas al aprobar.
    /// </summary>
    [HttpGet("carpetas")]
    public async Task<ActionResult<List<string>>> ListarCarpetas(
        [FromQuery] string carreraId, [FromQuery] string codigo, CancellationToken cancellationToken)
    {
        if (!await PuedeRevisar(carreraId, cancellationToken))
            return Forbid();
        var servibles = await CodigosServiblesAsync(carreraId, codigo, cancellationToken);
        return await dbContext.Materiales
            .Where(m => m.Estado == EstadosMaterial.Aprobado
                && m.CarreraId == carreraId
                && servibles.Contains(m.MateriaCodigo)
                && m.Carpeta != null)
            .Select(m => m.Carpeta!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Las equivalencias van del plan anterior al nuevo, pero el material sirve en los dos sentidos.</summary>
    private async Task<List<string>> CodigosServiblesAsync(
        string carreraId, string codigo, CancellationToken cancellationToken)
    {
        var codigos = await dbContext.MateriasPlanes
            .Where(m => m.CarreraId == carreraId && (m.Codigo == codigo || m.Equivalencias.Contains(codigo)))
            .Select(m => new { m.Codigo, m.Equivalencias })
            .ToListAsync(cancellationToken);
        return codigos
            .SelectMany(m => m.Codigo == codigo ? m.Equivalencias.Append(codigo) : [m.Codigo])
            .Append(codigo)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Cuánto material publicado tiene cada materia de la carrera, por código. No suma el de las equivalentes y no
    /// incluye las que no tienen nada.
    /// </summary>
    [HttpGet("cantidades")]
    public Task<Dictionary<string, int>> ContarPorMateria(
        [FromQuery] string carreraId, CancellationToken cancellationToken) =>
        dbContext.Materiales
            .Where(m => m.Estado == EstadosMaterial.Aprobado
                && m.CarreraId == carreraId
                && m.Carrera.Activa
                && m.Carrera.Centros.Any(c => c.Activo))
            .GroupBy(m => m.MateriaCodigo)
            .Select(g => new { g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Cantidad, cancellationToken);

    private async Task<string?> EnlazarMiniatura(Guid id, CancellationToken cancellationToken)
    {
        if (almacenes.Publicados is not { } publicados)
            return null;
        var clave = TareasMaterial.ClaveMiniatura(id);
        if (publicados is not AlmacenCarpeta)
            return await publicados.CrearEnlaceAsync(clave, "inline", PlazoMiniatura);

        // En desarrollo no hay enlaces: va adentro de la respuesta.
        await using var archivo = await publicados.AbrirAsync(clave, cancellationToken);
        if (archivo is null)
            return null;
        using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, cancellationToken);
        return $"data:image/jpeg;base64,{Convert.ToBase64String(memoria.ToArray())}";
    }

    /// <summary>Sube un PDF, o varias fotos que se unen en uno. Queda pendiente de revisión.</summary>
    [HttpPost]
    [RequestSizeLimit(MaximoPedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximoPedido)]
    public async Task<IActionResult> Subir([FromForm] SubirMaterialDto datos, CancellationToken cancellationToken)
    {
        if (!almacenes.Listos)
            return Problem(
                "Todavía no se puede subir material. Probá más adelante.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        if (datos.Archivos.Count == 0 || datos.Archivos.Any(a => a.Length == 0))
            return Invalido("Elegí un archivo que no esté vacío.");
        if (datos.Archivos.Count > MaximoFotos)
            return Invalido($"Podés subir hasta {MaximoFotos} fotos juntas.");
        if (datos.Archivos.Sum(a => a.Length) > MaximoBytes)
            return Invalido("Los archivos pesan más de 25 MB en total.");

        if (!await dbContext.Carreras.AnyAsync(
            c => c.Id == datos.CarreraId && c.Activa && c.Centros.Any(x => x.Activo), cancellationToken))
            return Invalido("Esa carrera no está abierta.");
        if (!await dbContext.MateriasPlanes.AnyAsync(
            m => m.CarreraId == datos.CarreraId && m.PlanNumero == datos.PlanNumero && m.Codigo == datos.MateriaCodigo,
            cancellationToken))
            return Invalido("Esa materia no está en el plan.");

        if (await dbContext.Materiales.CountAsync(
            m => m.SubidoPorId == UsuarioId && m.Estado == EstadosMaterial.Pendiente, cancellationToken) >= MaximoPendientes)
            return Problem(
                $"Ya tenés {MaximoPendientes} archivos sin revisar. Esperá a que el centro los revise para subir más.",
                statusCode: StatusCodes.Status409Conflict);

        var archivos = new List<byte[]>();
        foreach (var archivo in datos.Archivos)
        {
            using var memoria = new MemoryStream((int)archivo.Length);
            await archivo.CopyToAsync(memoria, cancellationToken);
            archivos.Add(memoria.ToArray());
        }

        var hashOriginal = CalcularHash(archivos);
        if (await BuscarDuplicado(hashOriginal, cancellationToken) is { } repetido)
            return repetido;

        ArchivoLimpio limpio;
        try
        {
            limpio = await limpiador.LimpiarAsync(archivos, cancellationToken);
        }
        catch (ArchivoInvalidoException error)
        {
            return Invalido(error.Message);
        }

        var material = new Material
        {
            CarreraId = datos.CarreraId,
            PlanNumero = datos.PlanNumero,
            MateriaCodigo = datos.MateriaCodigo,
            Titulo = string.IsNullOrWhiteSpace(datos.Titulo) ? null : datos.Titulo.Trim(),
            HashOriginal = hashOriginal,
            HashArchivo = CalcularHash([limpio.Contenido]),
            Paginas = limpio.Paginas,
            Tamano = limpio.Contenido.Length,
            SubidoPorId = UsuarioId,
            EnPendientes = true,
        };
        var clave = TareasMaterial.Clave(material.Id);
        // Desde acá no se cancela: si se corta la conexión, el archivo no puede quedar sin su registro.
        await almacenes.Pendientes!.GuardarAsync(clave, new MemoryStream(limpio.Contenido), CancellationToken.None);
        try
        {
            dbContext.Materiales.Add(material);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception error)
        {
            await almacenes.Pendientes.BorrarAsync(clave, CancellationToken.None);
            if (error is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } })
                return Repetido("Ese archivo ya está subido.");
            throw;
        }
        return StatusCode(StatusCodes.Status201Created);
    }

    /// <summary>Lo que subió el usuario, con su estado.</summary>
    [HttpGet("mios")]
    public Task<List<AporteDto>> ListarMios(CancellationToken cancellationToken) =>
        dbContext.Materiales
            .Where(m => m.SubidoPorId == UsuarioId)
            .OrderByDescending(m => m.SubidoEn)
            .Take(PorPagina)
            .Select(m => new AporteDto(
                m.Id,
                m.Carrera.Corto,
                dbContext.MateriasPlanes
                    .Where(x => x.CarreraId == m.CarreraId && x.PlanNumero == m.PlanNumero && x.Codigo == m.MateriaCodigo)
                    .Select(x => x.Nombre).FirstOrDefault(),
                m.Estado, m.Titulo, m.MotivoRechazo, m.SubidoEn, m.DecididoEn, m.AvisoVisto))
            .ToListAsync(cancellationToken);

    /// <summary>Marca como vistos los avisos que se le mostraron al usuario.</summary>
    [HttpPost("avisos/vistos")]
    public async Task<IActionResult> MarcarAvisos([FromBody] List<Guid> ids, CancellationToken cancellationToken)
    {
        await dbContext.Materiales
            .Where(m => m.SubidoPorId == UsuarioId && ids.Contains(m.Id))
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.AvisoVisto, true), cancellationToken);
        await dbContext.PedidosListos(UsuarioId)
            .Where(p => ids.Contains(p.MaterialId))
            .ExecuteDeleteAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Material de las carreras que revisa el usuario: lo pendiente, primero lo que más espera, o lo ya decidido.
    /// </summary>
    [HttpGet("revision")]
    public async Task<ActionResult<List<MaterialEnRevisionDto>>> ListarRevision(
        CancellationToken cancellationToken, [FromQuery] bool decididos = false)
    {
        var esAdministrador = EsAdministrador;
        var consulta = dbContext.Materiales.AsQueryable();
        if (!esAdministrador)
        {
            var carreras = await dbContext.CarrerasQueAdministra(UsuarioId).Select(c => c.Id).ToListAsync(cancellationToken);
            if (carreras.Count == 0)
                return Forbid();
            consulta = consulta.Where(m => carreras.Contains(m.CarreraId));
        }

        consulta = decididos
            ? consulta.Where(m => m.Estado != EstadosMaterial.Pendiente).OrderByDescending(m => m.DecididoEn)
            : consulta.Where(m => m.Estado == EstadosMaterial.Pendiente).OrderBy(m => m.SubidoEn);

        var limite = DateTimeOffset.UtcNow - TareasMaterial.PlazoRechazados;
        return await consulta
            .Take(PorPagina)
            .Select(m => new MaterialEnRevisionDto(
                m.Id, m.CarreraId, m.Carrera.Corto, m.PlanNumero, m.MateriaCodigo,
                dbContext.MateriasPlanes
                    .Where(x => x.CarreraId == m.CarreraId && x.PlanNumero == m.PlanNumero && x.Codigo == m.MateriaCodigo)
                    .Select(x => x.Nombre).FirstOrDefault(),
                m.Paginas, m.Tamano, m.SubidoEn, m.Estado, m.Tipo, m.Titulo, m.Anio, m.Carpeta, m.MotivoRechazo, m.DecididoEn,
                esAdministrador
                    ? m.Decisiones.OrderByDescending(d => d.Id).Select(d => d.Usuario!.Email).FirstOrDefault()
                    : null,
                esAdministrador && ((m.Estado == EstadosMaterial.Aprobado && !m.EnArchivo)
                    || (m.Estado == EstadosMaterial.Rechazado && m.DecididoEn > limite)),
                m.EnPendientes || m.EnPublicados || m.EnArchivo,
                m.Estado == EstadosMaterial.Aprobado && !m.TieneMiniatura && (m.EnPendientes || m.EnPublicados)))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Carreras cuyo registro de revisiones puede ver el usuario, con las personas por las que puede filtrar.</summary>
    [HttpGet("registro/carreras")]
    public async Task<List<CarreraConRegistroDto>> ListarCarrerasConRegistro(CancellationToken cancellationToken)
    {
        var carreras = await CarrerasConRegistro()
            .OrderBy(c => c.Nombre)
            .Select(c => new { c.Id, c.Nombre })
            .ToListAsync(cancellationToken);
        var revisores = await dbContext.DecisionesMateriales
            .Where(d => d.UsuarioId != null
                && d.Material.Estado != EstadosMaterial.Pendiente
                && !d.Material.Decisiones.Any(otra => otra.Id > d.Id)
                && CarrerasConRegistro().Any(c => c.Id == d.Material.CarreraId))
            .Select(d => new { d.Material.CarreraId, Id = d.UsuarioId!.Value, Email = d.Usuario!.Email! })
            .Distinct()
            .OrderBy(r => r.Email)
            .ToListAsync(cancellationToken);
        return carreras.ConvertAll(c => new CarreraConRegistroDto(
            c.Id, c.Nombre,
            revisores.Where(r => r.CarreraId == c.Id).Select(r => new RevisorDto(r.Id, r.Email)).ToList()));
    }

    /// <summary>
    /// Quién aprobó o rechazó cada material de una carrera, primero lo más reciente. Lo ven la presidencia y la
    /// vicepresidencia de sus centros a cargo, y los administradores generales.
    /// </summary>
    [HttpGet("registro")]
    public async Task<ActionResult<RegistroDto>> ListarRegistro(
        [FromQuery] FiltroRegistroDto filtro, CancellationToken cancellationToken)
    {
        if (!await CarrerasConRegistro().AnyAsync(c => c.Id == filtro.CarreraId, cancellationToken))
            return Forbid();

        var materiales = dbContext.Materiales
            .Where(m => m.CarreraId == filtro.CarreraId && m.Estado != EstadosMaterial.Pendiente);
        if (!string.IsNullOrEmpty(filtro.Estado))
            materiales = materiales.Where(m => m.Estado == filtro.Estado);
        if (!string.IsNullOrEmpty(filtro.Tipo))
            materiales = materiales.Where(m => m.Tipo == filtro.Tipo);
        if (!string.IsNullOrEmpty(filtro.Plan))
            materiales = materiales.Where(m => m.PlanNumero == filtro.Plan);
        if (!string.IsNullOrEmpty(filtro.Materia))
            materiales = materiales.Where(m => m.MateriaCodigo == filtro.Materia);
        if (filtro.AnioCursada is { } anio)
            materiales = materiales.Where(m => dbContext.MateriasPlanes.Any(x =>
                x.CarreraId == m.CarreraId && x.PlanNumero == m.PlanNumero && x.Codigo == m.MateriaCodigo
                && (x.Anio ?? FiltroRegistroDto.SinFijo) == anio));
        if (filtro.Cuatrimestre is { } cuatrimestre)
            materiales = materiales.Where(m => dbContext.MateriasPlanes.Any(x =>
                x.CarreraId == m.CarreraId && x.PlanNumero == m.PlanNumero && x.Codigo == m.MateriaCodigo
                && (x.Cuatrimestre ?? FiltroRegistroDto.SinFijo) == cuatrimestre));
        if (filtro.RevisorId is { } revisorId)
            materiales = materiales.Where(m =>
                m.Decisiones.OrderByDescending(d => d.Id).Select(d => d.UsuarioId).FirstOrDefault() == revisorId);
        if (filtro.Desde is { } desde)
        {
            var inicio = InicioDelDia(desde);
            materiales = materiales.Where(m => m.DecididoEn >= inicio);
        }
        if (filtro.Hasta is { } hasta && hasta < DateOnly.MaxValue)
        {
            var fin = InicioDelDia(hasta.AddDays(1));
            materiales = materiales.Where(m => m.DecididoEn < fin);
        }

        var consulta = materiales
            .OrderByDescending(m => m.DecididoEn)
            .ThenBy(m => m.Id)
            .Select(m => new RevisionRegistradaDto(
                m.Id, m.Estado, m.Tipo, m.Titulo, m.Anio, m.Carpeta, m.PlanNumero, m.MateriaCodigo,
                dbContext.MateriasPlanes
                    .Where(x => x.CarreraId == m.CarreraId && x.PlanNumero == m.PlanNumero && x.Codigo == m.MateriaCodigo)
                    .Select(x => x.Nombre).FirstOrDefault(),
                m.MotivoRechazo, m.DecididoEn!.Value,
                m.Decisiones.OrderByDescending(d => d.Id).Select(d => d.Usuario!.Email).FirstOrDefault(),
                m.EnPendientes || m.EnPublicados || m.EnArchivo));

        var salto = filtro.Pagina * RegistroPorPagina;
        var palabras = Normalizar(filtro.Texto ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (palabras.Length == 0)
            return new RegistroDto(
                await materiales.CountAsync(cancellationToken),
                await consulta.Skip(salto).Take(RegistroPorPagina).ToListAsync(cancellationToken));

        // Se busca acá y no en la base, que para ignorar las tildes necesita una extensión.
        var encontradas = (await consulta.ToListAsync(cancellationToken)).FindAll(r =>
        {
            var texto = Normalizar($"{r.Titulo} {r.Carpeta} {r.Materia} {r.MateriaCodigo} {r.MotivoRechazo} {r.DecididoPor}");
            return palabras.All(texto.Contains);
        });
        return new RegistroDto(encontradas.Count, encontradas.Skip(salto).Take(RegistroPorPagina).ToList());
    }

    /// <summary>Se consulta en la base en cada pedido, así un cambio de cargo tiene efecto inmediato.</summary>
    private IQueryable<Carrera> CarrerasConRegistro() =>
        EsAdministrador ? dbContext.Carreras : dbContext.CarrerasQueConduce(UsuarioId);

    /// <summary>En hora argentina, que no cambia en el año.</summary>
    private static DateTimeOffset InicioDelDia(DateOnly dia) =>
        new DateTimeOffset(dia.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-3)).ToUniversalTime();

    /// <summary>Sin tildes ni mayúsculas, igual que <c>apps/web/src/scripts/busqueda.ts</c>.</summary>
    private static string Normalizar(string texto) =>
        string.Concat(texto.Normalize(NormalizationForm.FormD)
            .Where(letra => CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();

    [HttpPost("{id:guid}/aprobar")]
    public Task<IActionResult> Aprobar(Guid id, AprobarMaterialDto datos, CancellationToken cancellationToken)
    {
        if (!TiposMaterial.Todos.Contains(datos.Tipo))
            return Task.FromResult<IActionResult>(Invalido("El tipo de material no es válido."));
        if (datos.Anio is { } anio && (anio < 1973 || anio > DateTime.UtcNow.Year))
            return Task.FromResult<IActionResult>(Invalido("Revisá el año del material."));

        return Decidir(id, EstadosMaterial.Aprobado, null, material =>
        {
            material.Tipo = datos.Tipo;
            material.Titulo = datos.Titulo.Trim();
            material.Anio = datos.Anio;
            material.Carpeta = string.IsNullOrWhiteSpace(datos.Carpeta) ? null : datos.Carpeta.Trim();
            material.UltimaLectura = DateTimeOffset.UtcNow;
        }, cancellationToken);
    }

    /// <summary>
    /// Guarda la imagen de la primera página de un material aprobado. La arma el navegador de quien lo revisa, para no
    /// gastar la CPU de la API.
    /// </summary>
    [HttpPut("{id:guid}/miniatura")]
    [RequestSizeLimit(MaximoMiniatura + 10 * 1024)]
    public async Task<IActionResult> GuardarMiniatura(Guid id, IFormFile imagen, CancellationToken cancellationToken)
    {
        if (almacenes.Publicados is not { } publicados)
            return Problem("Falta configurar los almacenamientos.", statusCode: StatusCodes.Status503ServiceUnavailable);
        var material = await dbContext.Materiales.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (material is null || !await PuedeRevisar(material.CarreraId, cancellationToken))
            return NotFound();
        if (material.Estado != EstadosMaterial.Aprobado)
            return Repetido("Este material no está publicado.");
        if (imagen.Length > MaximoMiniatura)
            return Invalido("La vista previa pesa demasiado.");

        using var memoria = new MemoryStream((int)imagen.Length);
        await imagen.CopyToAsync(memoria, cancellationToken);
        byte[] limpia;
        try
        {
            limpia = LimpiadorArchivos.LimpiarMiniatura(memoria.ToArray());
        }
        catch (ArchivoInvalidoException error)
        {
            return Invalido(error.Message);
        }

        // Desde acá no se cancela, para no dejar la imagen guardada sin su marca.
        await publicados.GuardarAsync(
            TareasMaterial.ClaveMiniatura(id), new MemoryStream(limpia), CancellationToken.None);
        // Sin filtrar por estado: si se revirtió mientras tanto, la marca hace que TareasMaterial la borre.
        await dbContext.Materiales
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.TieneMiniatura, true), CancellationToken.None);
        return NoContent();
    }

    [HttpPost("{id:guid}/rechazar")]
    public Task<IActionResult> Rechazar(Guid id, RechazarMaterialDto datos, CancellationToken cancellationToken) =>
        Decidir(id, EstadosMaterial.Rechazado, datos.Motivo.Trim(), _ => { }, cancellationToken);

    /// <summary>Vuelve a dejar pendiente un material ya decidido. Si estaba publicado, deja de verse en el momento.</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpPost("{id:guid}/revertir")]
    public async Task<IActionResult> Revertir(Guid id, CancellationToken cancellationToken)
    {
        var material = await dbContext.Materiales.FindAsync([id], cancellationToken);
        if (material is null)
            return NotFound();
        if (material.Estado == EstadosMaterial.Pendiente)
            return Repetido("Este material ya está pendiente.");
        if (material.EnArchivo)
            return Repetido("Este material está archivado. Para revertirlo, primero volvé a subir su archivo.");
        if (material.Estado == EstadosMaterial.Rechazado
            && material.DecididoEn <= DateTimeOffset.UtcNow - TareasMaterial.PlazoRechazados)
            return Repetido("Pasó el plazo para revertir el rechazo y el archivo se borra.");

        material.Estado = EstadosMaterial.Pendiente;
        material.DecididoEn = null;
        material.MotivoRechazo = null;
        material.AvisoVisto = true;
        return await GuardarDecision(material, "revertido", null, cancellationToken);
    }

    /// <summary>Pide que un material archivado se pueda volver a abrir completo.</summary>
    [HttpPost("{id:guid}/pedir")]
    public async Task<IActionResult> Pedir(Guid id, CancellationToken cancellationToken)
    {
        var material = await dbContext.Materiales.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (material is null || !await EstaPublicado(material, cancellationToken))
            return NotFound();
        if (material.EnPublicados || !material.EnArchivo)
            return Repetido("Este material ya se puede abrir completo. Recargá la página.");

        dbContext.PedidosArchivos.Add(new PedidoArchivo { MaterialId = id, UsuarioId = UsuarioId });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Ya lo había pedido.
        }
        return NoContent();
    }

    /// <summary>Lo que pidió el usuario y ya se puede abrir. Deja de aparecer cuando ve el aviso.</summary>
    [HttpGet("pedidos/listos")]
    public Task<List<PedidoListoDto>> ListarPedidosListos(CancellationToken cancellationToken) =>
        dbContext.PedidosListos(UsuarioId)
            .OrderBy(p => p.Fecha)
            .Select(p => new PedidoListoDto(p.MaterialId, p.Material.Titulo!))
            .ToListAsync(cancellationToken);

    /// <summary>Material archivado que alguien pidió, primero lo que más espera.</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpGet("pedidos")]
    public Task<List<PedidoArchivoDto>> ListarPedidos(CancellationToken cancellationToken) =>
        dbContext.MaterialesPedidos
            .OrderBy(m => m.Pedidos.Min(p => p.Fecha))
            .Take(PorPagina)
            .Select(m => new PedidoArchivoDto(
                m.Id, TareasMaterial.Clave(m.Id), m.Carrera.Corto,
                dbContext.MateriasPlanes
                    .Where(x => x.CarreraId == m.CarreraId && x.PlanNumero == m.PlanNumero && x.Codigo == m.MateriaCodigo)
                    .Select(x => x.Nombre).FirstOrDefault(),
                m.Titulo!, m.Anio, m.Paginas, m.Tamano, m.Pedidos.Count, m.Pedidos.Min(p => p.Fecha)))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Vuelve a publicar completo un material archivado. La API no llega al archivo: lo sube la administración, y tiene
    /// que ser el mismo, byte por byte, así que ya está limpio y revisado.
    /// </summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpPost("{id:guid}/devolver")]
    [RequestSizeLimit(MaximoPedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximoPedido)]
    public async Task<IActionResult> Devolver(Guid id, IFormFile archivo, CancellationToken cancellationToken)
    {
        if (!almacenes.Listos)
            return Problem("Falta configurar los almacenamientos.", statusCode: StatusCodes.Status503ServiceUnavailable);
        var material = await dbContext.Materiales.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (material is null)
            return NotFound();
        if (!material.EnArchivo || material.EnPublicados)
            return Repetido("Este material no está archivado.");

        using var memoria = new MemoryStream((int)archivo.Length);
        await archivo.CopyToAsync(memoria, cancellationToken);
        if (CalcularHash([memoria.ToArray()]) != material.HashArchivo)
            return Invalido($"Ese no es el archivo que se había publicado. Buscá {TareasMaterial.Clave(id)}.");

        if (await ControlarLugar(material, cancellationToken) is { } sinLugar)
            return sinLugar;

        memoria.Position = 0;
        await almacenes.Publicados!.GuardarAsync(TareasMaterial.Clave(id), memoria, cancellationToken);
        await dbContext.Materiales
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(m => m
                .SetProperty(x => x.EnPublicados, true)
                .SetProperty(x => x.UltimaLectura, DateTimeOffset.UtcNow), cancellationToken);
        tareas.Avisar();
        return NoContent();
    }

    /// <summary>
    /// Lleva al PDF, o a su primera página si está archivado. Lo aprobado lo lee cualquiera con sesión; el resto, solo
    /// quien lo puede revisar. El archivo no pasa por la API, que tiene poca salida de datos: va con un enlace que vence.
    /// </summary>
    [HttpGet("{id:guid}/archivo")]
    [EnableRateLimiting(LimiteAperturas.Politica)]
    public async Task<IActionResult> Descargar(Guid id, CancellationToken cancellationToken)
    {
        var material = await dbContext.Materiales.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (material is null)
            return NotFound();

        var publicado = await EstaPublicado(material, cancellationToken);
        // 404 y no 403, para no confirmar que existe.
        if (!publicado && !await PuedeRevisar(material.CarreraId, cancellationToken))
            return NotFound();

        var archivado = material.EnArchivo && !material.EnPublicados;
        if (await tareas.UbicarAsync(material, cancellationToken) is not { } lugar)
            return Problem(
                "No pudimos abrir el archivo. Probá de nuevo más tarde.",
                statusCode: StatusCodes.Status503ServiceUnavailable);

        // Ver la muestra no cuenta.
        if (publicado && !archivado && EsVisitaNueva(id))
            await dbContext.Materiales
                .Where(m => m.Id == id)
                .ExecuteUpdateAsync(m => m
                    .SetProperty(x => x.Visitas, x => x.Visitas + 1)
                    .SetProperty(x => x.UltimaLectura, DateTimeOffset.UtcNow), cancellationToken);

        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var disposicion = Almacenes.Disposicion(material.Titulo, archivado);
        if (await lugar.Almacen.CrearEnlaceAsync(lugar.Clave, disposicion, PlazoEnlace) is { } enlace)
            return Redirect(enlace);

        // Sin enlaces, como en desarrollo, lo entrega la API.
        if (await lugar.Almacen.AbrirAsync(lugar.Clave, cancellationToken) is not { } archivo)
            return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentDisposition = disposicion;
        return File(archivo, "application/pdf");
    }

    /// <summary>
    /// Cuenta una visita por persona y por día. Quién abrió qué queda solo en memoria, así que si la API se reinicia o se
    /// duerme puede contar de nuevo. No cuenta cuando el código del sitio lee el archivo para crear la miniatura.
    /// </summary>
    private bool EsVisitaNueva(Guid materialId)
    {
        if (Request.Headers["Sec-Fetch-Dest"] == "empty")
            return false;
        var clave = ("visita", materialId, UsuarioId);
        if (cache.TryGetValue(clave, out _))
            return false;
        cache.Set(clave, true, TimeSpan.FromDays(1));
        return true;
    }

    /// <summary>Igual que en el listado: si la carrera se cierra, su material deja de verse.</summary>
    private async Task<bool> EstaPublicado(Material material, CancellationToken cancellationToken) =>
        material.Estado == EstadosMaterial.Aprobado && await dbContext.Carreras.AnyAsync(
            c => c.Id == material.CarreraId && c.Activa && c.Centros.Any(x => x.Activo), cancellationToken);

    private async Task<IActionResult> Decidir(
        Guid id, string estado, string? motivo, Action<Material> completar, CancellationToken cancellationToken)
    {
        var material = await dbContext.Materiales.FindAsync([id], cancellationToken);
        if (material is null || !await PuedeRevisar(material.CarreraId, cancellationToken))
            return NotFound();
        if (material.Estado != EstadosMaterial.Pendiente)
            return Repetido("Otra persona ya revisó este material.");
        if (estado == EstadosMaterial.Aprobado && await ControlarLugar(material, cancellationToken) is { } sinLugar)
            return sinLugar;

        completar(material);
        material.Estado = estado;
        material.MotivoRechazo = motivo;
        material.DecididoEn = DateTimeOffset.UtcNow;
        material.AvisoVisto = false;
        return await GuardarDecision(material, estado, motivo, cancellationToken);
    }

    /// <summary>Si no se puede medir el espacio, tampoco se publica: es lo que evita que cobren de más.</summary>
    private async Task<IActionResult?> ControlarLugar(Material material, CancellationToken cancellationToken)
    {
        if (!almacenes.Listos)
            return Problem("Falta configurar los almacenamientos.", statusCode: StatusCodes.Status503ServiceUnavailable);
        try
        {
            return await tareas.HayLugarAsync(dbContext, material.Tamano, cancellationToken)
                ? null
                : Problem(
                    "No queda lugar para publicar más material. Avisale a la administración del sitio.",
                    statusCode: StatusCodes.Status507InsufficientStorage);
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(error, "No se pudo medir el espacio de los publicados.");
            return Problem(
                "No pudimos comprobar si queda lugar. Probá de nuevo más tarde.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private async Task<IActionResult> GuardarDecision(
        Material material, string accion, string? motivo, CancellationToken cancellationToken)
    {
        dbContext.DecisionesMateriales.Add(
            new DecisionMaterial { MaterialId = material.Id, UsuarioId = UsuarioId, Accion = accion, Motivo = motivo });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Repetido("Este material cambió mientras lo revisabas. Recargá la página.");
        }
        tareas.Avisar();
        return NoContent();
    }

    /// <summary>Se consulta en la base en cada pedido, así un cambio en el centro tiene efecto inmediato.</summary>
    private async Task<bool> PuedeRevisar(string carreraId, CancellationToken cancellationToken) =>
        EsAdministrador
        || await dbContext.CarrerasQueAdministra(UsuarioId).AnyAsync(c => c.Id == carreraId, cancellationToken);

    private async Task<IActionResult?> BuscarDuplicado(string hash, CancellationToken cancellationToken)
    {
        var estado = await dbContext.Materiales
            .Where(m => m.HashOriginal == hash || m.HashArchivo == hash)
            .Select(m => m.Estado)
            .FirstOrDefaultAsync(cancellationToken);
        return estado switch
        {
            null => null,
            EstadosMaterial.Aprobado => Repetido("Ese archivo ya está publicado. No hace falta subirlo de nuevo."),
            EstadosMaterial.Rechazado => Repetido("Ese archivo ya se revisó y no se aceptó."),
            _ => Repetido("Ese archivo ya está subido y espera revisión."),
        };
    }

    /// <summary>De un solo archivo es su SHA-256; de varios, el de todos sus SHA-256 en orden.</summary>
    private static string CalcularHash(IReadOnlyList<byte[]> archivos) =>
        Convert.ToHexStringLower(archivos.Count == 1
            ? SHA256.HashData(archivos[0])
            : SHA256.HashData(archivos.SelectMany(SHA256.HashData).ToArray()));

    private ObjectResult Invalido(string detalle) => Problem(detalle, statusCode: StatusCodes.Status400BadRequest);

    private ObjectResult Repetido(string detalle) => Problem(detalle, statusCode: StatusCodes.Status409Conflict);
}
