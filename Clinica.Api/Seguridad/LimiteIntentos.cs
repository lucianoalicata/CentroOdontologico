using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinica.Api.Seguridad;

/// <summary>Intentos permitidos en una ventana de tiempo.</summary>
public sealed class LimiteVentana
{
    public int Permitidos { get; set; }
    public int VentanaSegundos { get; set; }
}

/// <summary>
/// Límite de intentos de las operaciones anónimas que pueden usarse para adivinar contraseñas o
/// crear cuentas en masa. Se cuenta por dirección IP de origen, en ventanas fijas.
/// </summary>
public sealed class LimiteIntentosSettings
{
    public const string Seccion = "LimiteIntentos";

    public LimiteVentana Login { get; set; } = new() { Permitidos = 10, VentanaSegundos = 60 };
    public LimiteVentana Registro { get; set; } = new() { Permitidos = 5, VentanaSegundos = 900 };
}

public static class PoliticasLimite
{
    public const string Login = nameof(Login);
    public const string Registro = nameof(Registro);

    /// <summary>
    /// Registra las políticas de límite. Si la API queda detrás de un proxy inverso, hay que
    /// configurar los encabezados reenviados para que la IP sea la del cliente y no la del proxy.
    /// </summary>
    public static IServiceCollection AddLimiteIntentos(this IServiceCollection services, IConfiguration configuracion)
    {
        var limites = configuracion.GetSection(LimiteIntentosSettings.Seccion).Get<LimiteIntentosSettings>()
            ?? new LimiteIntentosSettings();

        return services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.AddPolicy(Login, contexto => PorIp(contexto, limites.Login));
            opciones.AddPolicy(Registro, contexto => PorIp(contexto, limites.Registro));
            opciones.OnRejected = ResponderAsync;
        });
    }

    private static RateLimitPartition<string> PorIp(HttpContext contexto, LimiteVentana limite) =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexto.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, limite.Permitidos),
                Window = TimeSpan.FromSeconds(Math.Max(1, limite.VentanaSegundos)),
                QueueLimit = 0,
            });

    private static async ValueTask ResponderAsync(OnRejectedContext rechazo, CancellationToken ct)
    {
        var respuesta = rechazo.HttpContext.Response;
        var espera = rechazo.Lease.TryGetMetadata(MetadataName.RetryAfter, out var reintento)
            ? (int)Math.Ceiling(reintento.TotalSeconds)
            : (int?)null;
        if (espera is not null)
            respuesta.Headers.RetryAfter = espera.Value.ToString(CultureInfo.InvariantCulture);

        await respuesta.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Demasiados intentos",
            Detail = espera is null
                ? "Hiciste demasiados intentos. Esperá unos minutos y volvé a probar."
                : $"Hiciste demasiados intentos. Volvé a probar en {espera} segundos.",
        }, ct);
    }
}
