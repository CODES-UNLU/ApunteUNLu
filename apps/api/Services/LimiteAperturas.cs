using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Services;

/// <summary>
/// Limita cuántos archivos abre cada persona, porque R2 cobra las lecturas que pasan de su cuota gratuita.
/// La cuenta está en memoria: empieza de cero si la API se reinicia o se duerme.
/// </summary>
public static class LimiteAperturas
{
    public const string Politica = "aperturas";

    private const int PorHora = 100;

    public static IServiceCollection AddLimiteAperturas(this IServiceCollection servicios) =>
        servicios.AddRateLimiter(opciones =>
        {
            opciones.AddPolicy(Politica, contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PorHora, Window = TimeSpan.FromHours(1) }));

            opciones.OnRejected = async (contexto, cancellationToken) =>
            {
                var respuesta = contexto.HttpContext.Response;
                respuesta.StatusCode = StatusCodes.Status429TooManyRequests;
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    respuesta.Headers.RetryAfter = ((int)espera.TotalSeconds).ToString();
                // Texto simple: los archivos se abren en una pestaña, así que se lee tal cual.
                respuesta.ContentType = "text/plain; charset=utf-8";
                await respuesta.WriteAsync(
                    "Abriste muchos archivos en poco tiempo. Esperá un rato y probá de nuevo.", cancellationToken);
            };
        });
}
