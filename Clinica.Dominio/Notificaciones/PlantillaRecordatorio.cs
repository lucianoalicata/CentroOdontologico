using System.Globalization;

namespace Clinica.Dominio.Notificaciones;

/// <summary>Datos del turno que se recuerda (el módulo Notificaciones no conoce las entidades de Turnos).</summary>
public sealed record TurnoARecordar(
    int TurnoId,
    int PacienteId,
    string Paciente,
    string? Telefono,
    string? Email,
    DateOnly Fecha,
    TimeOnly Hora,
    string Odontologo);

/// <summary>Mensaje listo para entregar por el canal que corresponda (email, WhatsApp, SMS).</summary>
public sealed record MensajeNotificacion(int PacienteId, string? Email, string? Telefono, string Asunto, string Texto);

/// <summary>
/// Texto del recordatorio de turno. Se envía el día anterior e indica cómo cancelar: con 24 horas
/// de anticipación desde el portal o llamando a la clínica.
/// </summary>
public static class PlantillaRecordatorio
{
    public const string NombreClinicaPredeterminado = "Centro Odontológico";
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

    /// <param name="nombreClinica">Nombre configurado de la clínica.</param>
    /// <param name="telefonoClinica">Teléfono para avisar; si no está cargado, se pide llamar a la clínica.</param>
    public static MensajeNotificacion Armar(
        TurnoARecordar turno, string nombreClinica = NombreClinicaPredeterminado, string? telefonoClinica = null)
    {
        var dia = turno.Fecha.ToString("dddd d 'de' MMMM", Cultura);
        var hora = turno.Hora.ToString("HH:mm", Cultura);
        var texto =
            $"Hola, {turno.Paciente}. Te recordamos tu turno en {nombreClinica} el {dia} a las {hora} " +
            $"con {turno.Odontologo}. Si no podés asistir, avisanos " +
            (string.IsNullOrWhiteSpace(telefonoClinica) ? "llamando a la clínica." : $"al {telefonoClinica}.");

        return new MensajeNotificacion(turno.PacienteId, turno.Email, turno.Telefono, $"Recordatorio de turno: {dia}", texto);
    }
}
