using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Turnos;

/// <summary>
/// Reglas para los turnos que el paciente reserva o cancela por su cuenta desde el portal.
/// Las reservas por teléfono o en recepción las gestiona el personal y no tienen estos topes.
/// </summary>
public static class ReglasReservaPaciente
{
    public static readonly TimeSpan AnticipacionMinimaReserva = TimeSpan.FromHours(2);
    public static readonly TimeSpan AnticipacionMinimaCancelacion = TimeSpan.FromHours(24);
    public const int MaximoTurnosPendientes = 3;

    /// <summary>True si la franja empieza con la anticipación mínima para reservarla en línea.</summary>
    public static bool AdmiteReserva(DateTime inicio, DateTime ahora) => inicio - ahora >= AnticipacionMinimaReserva;

    public static void ValidarReserva(DateTime inicio, DateTime ahora, int turnosPendientesDelPaciente)
    {
        if (!AdmiteReserva(inicio, ahora))
            throw new DomainException(
                $"Los turnos en línea se reservan con al menos {AnticipacionMinimaReserva.TotalHours:0} horas de anticipación. " +
                "Para antes, comunicate con la clínica.");

        if (turnosPendientesDelPaciente >= MaximoTurnosPendientes)
            throw new DomainException(
                $"Ya tenés {MaximoTurnosPendientes} turnos pendientes. Para reservar otro, cancelá alguno o comunicate con la clínica.");
    }

    /// <summary>True si el paciente todavía puede cancelar el turno desde el portal.</summary>
    public static bool AdmiteCancelacion(DateTime inicio, DateTime ahora) =>
        inicio - ahora >= AnticipacionMinimaCancelacion;

    public static void ValidarCancelacion(DateTime inicio, DateTime ahora)
    {
        if (!AdmiteCancelacion(inicio, ahora))
            throw new DomainException(
                $"Los turnos se cancelan en línea con al menos {AnticipacionMinimaCancelacion.TotalHours:0} horas de anticipación. " +
                "Para cancelarlo ahora, comunicate con la clínica.");
    }
}
