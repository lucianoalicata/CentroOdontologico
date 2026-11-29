namespace Clinica.Aplicacion.HistoriaClinica.Puertos;

/// <summary>Datos del turno que necesita la historia clínica para vincular una entrada con su atención.</summary>
public record TurnoAtencionDto(int OdontologoId, int? PacienteId, bool EnCurso);

/// <summary>
/// Lectura de datos de Turnos que necesita la historia clínica.
/// La historia referencia al turno solo por Id.
/// </summary>
public interface IConsultaTurnos
{
    /// <summary>El turno con ese id, o null si no existe.</summary>
    Task<TurnoAtencionDto?> ObtenerAsync(int turnoId, CancellationToken ct = default);
}
