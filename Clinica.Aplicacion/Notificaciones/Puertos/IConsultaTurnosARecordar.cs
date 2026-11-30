using Clinica.Dominio.Notificaciones;

namespace Clinica.Aplicacion.Notificaciones.Puertos;

/// <summary>Turnos programados pendientes de una fecha, con los datos de contacto del paciente.</summary>
public interface IConsultaTurnosARecordar
{
    Task<IReadOnlyList<TurnoARecordar>> ListarAsync(DateOnly fecha, CancellationToken ct = default);
}
