namespace Clinica.Aplicacion.Identidad.Puertos;

/// <summary>
/// Lectura del módulo de Turnos que necesita el padrón de pacientes (se referencia solo por Id).
/// </summary>
public interface IConsultaTurnosPaciente
{
    /// <summary>
    /// Turnos del paciente que siguen en agenda: pendientes desde la fecha indicada o en curso.
    /// </summary>
    Task<int> ContarTurnosPendientesAsync(int pacienteId, DateOnly desde, CancellationToken ct = default);
}
