using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Paneles.Dtos;

/// <summary>Turno del día en un panel: horario, estado, paciente y profesional, sin datos clínicos.</summary>
public record TurnoPanelDto(
    int TurnoId,
    string? HoraInicio,
    EstadoTurno Estado,
    TipoTurno Tipo,
    int? PacienteId,
    string Paciente,
    int OdontologoId,
    string Odontologo,
    string? Motivo,
    string? HoraLlegada = null);

/// <summary>Turnos del día de un profesional, en total y por estado.</summary>
public record ResumenProfesionalDto(
    int OdontologoId,
    string Odontologo,
    int Total,
    int Pendientes,
    int EnCurso,
    int Finalizados,
    int Ausentes,
    int Cancelados);

public record CobroPorMedioDto(MedioPago Medio, int Cantidad, decimal Total);

public record CobrosDelDiaDto(int Cantidad, decimal Total, IReadOnlyList<CobroPorMedioDto> PorMedio);

/// <param name="PendientesFacturar">Turnos finalizados de los últimos días sin cargo vigente.</param>
public record PanelRecepcionDto(
    DateOnly Fecha,
    IReadOnlyList<ResumenProfesionalDto> Profesionales,
    IReadOnlyList<TurnoPanelDto> ProximasLlegadas,
    int PendientesFacturar,
    int DiasPendientesFacturar,
    CobrosDelDiaDto Cobros,
    int EnEspera = 0);

public record PacienteRecienteDto(int PacienteId, string Paciente, DateOnly UltimaAtencion);

/// <summary>Alertas médicas de un paciente del día (solo para el odontólogo).</summary>
public record AlertaPacienteDto(int PacienteId, string Paciente, string? HoraInicio, string Alertas);

public record PanelOdontologoDto(
    DateOnly Fecha,
    IReadOnlyList<TurnoPanelDto> Agenda,
    IReadOnlyList<PacienteRecienteDto> PacientesRecientes,
    IReadOnlyList<AlertaPacienteDto> Alertas);

/// <summary>Turnos de un profesional en el período, por resultado.</summary>
public record TurnosProfesionalMesDto(
    int OdontologoId,
    string Odontologo,
    int Atendidos,
    int Ausentes,
    int Cancelados,
    decimal PorcentajeAusentismo);

public record FacturacionMesDto(decimal Total, decimal ObrasSociales, decimal Pacientes);

/// <summary>
/// Indicadores de un mes. El ausentismo es ausentes sobre (atendidos + ausentes): los cancelados no
/// cuentan porque liberaron el turno a tiempo.
/// </summary>
public record IndicadoresMesDto(
    int Anio,
    int Mes,
    int Atendidos,
    int Ausentes,
    int Cancelados,
    decimal PorcentajeAusentismo,
    FacturacionMesDto Facturado,
    decimal Cobrado,
    IReadOnlyList<CobroPorMedioDto> CobradoPorMedio,
    IReadOnlyList<TurnosProfesionalMesDto> PorProfesional);
