using Clinica.Aplicacion.Notificaciones.Puertos;
using Clinica.Dominio.Notificaciones;
using Microsoft.Extensions.Logging;

namespace Clinica.Infraestructura.Notificaciones;

/// <summary>
/// Notificador de desarrollo: deja el mensaje en el registro de la aplicación en lugar de enviarlo.
/// Para enviar de verdad se registra otro adaptador (email, WhatsApp) en su lugar.
/// </summary>
public class NotificadorRegistro : INotificador
{
    private readonly ILogger<NotificadorRegistro> _logger;

    public NotificadorRegistro(ILogger<NotificadorRegistro> logger) => _logger = logger;

    public Task<bool> EnviarAsync(MensajeNotificacion mensaje, CancellationToken ct = default)
    {
        _logger.LogInformation("Recordatorio para el paciente {PacienteId}: {Asunto}", mensaje.PacienteId, mensaje.Asunto);
        return Task.FromResult(true);
    }
}
