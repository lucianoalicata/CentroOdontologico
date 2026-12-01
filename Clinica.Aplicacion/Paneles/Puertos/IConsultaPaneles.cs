using Clinica.Aplicacion.Paneles.Dtos;

namespace Clinica.Aplicacion.Paneles.Puertos;

/// <summary>
/// Lecturas de varios módulos (Turnos, Identidad, Pagos e Historia clínica) para los paneles de inicio.
/// Son consultas de solo lectura; las reglas de acceso las aplica <c>PanelesService</c>.
/// </summary>
public interface IConsultaPaneles
{
    /// <summary>Turnos del día (todos los estados), por horario; de un profesional si se indica.</summary>
    Task<IReadOnlyList<TurnoPanelDto>> TurnosDelDiaAsync(DateOnly fecha, int? odontologoId, CancellationToken ct = default);

    /// <summary>Turnos finalizados en el rango sin ningún cargo vigente.</summary>
    Task<int> ContarPendientesFacturarAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    /// <summary>Pagos registrados en el intervalo [desde, hasta) en UTC, de cargos no anulados.</summary>
    Task<CobrosDelDiaDto> CobrosAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);

    /// <summary>Últimos pacientes distintos atendidos (turno finalizado) por el profesional hasta la fecha.</summary>
    Task<IReadOnlyList<PacienteRecienteDto>> PacientesRecientesAsync(
        int odontologoId, DateOnly hasta, int cantidad, CancellationToken ct = default);

    /// <summary>Alertas médicas cargadas de los pacientes indicados (los que no tienen, no aparecen).</summary>
    Task<IReadOnlyDictionary<int, string>> AlertasMedicasAsync(IEnumerable<int> pacienteIds, CancellationToken ct = default);

    /// <summary>Turnos atendidos, ausentes y cancelados por profesional en el rango de fechas (inclusive).</summary>
    Task<IReadOnlyList<TurnosProfesionalMesDto>> TurnosPorProfesionalAsync(
        DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    /// <summary>Cargos vigentes (no anulados) con fecha en el rango: total, parte de obras sociales y del paciente.</summary>
    Task<FacturacionMesDto> FacturadoAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
}
