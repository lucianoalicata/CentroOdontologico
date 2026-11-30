using Clinica.Dominio.Notificaciones;

namespace Clinica.Aplicacion.Notificaciones.Puertos;

/// <summary>
/// Entrega de mensajes al paciente. Hoy los deja en el registro de la aplicación; un proveedor de
/// email, SMS o WhatsApp se agrega como otro adaptador sin cambiar los casos de uso.
/// </summary>
public interface INotificador
{
    /// <summary>True si el mensaje se entregó al proveedor.</summary>
    Task<bool> EnviarAsync(MensajeNotificacion mensaje, CancellationToken ct = default);
}
