using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Dtos;

public record OdontologoResumenDto(int Id, string Nombre, string Especialidad);

/// <summary>Turno visto por el paciente, con el profesional y si todavía puede cancelarlo en línea.</summary>
public record TurnoPacienteDto(
    int Id,
    TipoTurno Tipo,
    EstadoTurno Estado,
    DateOnly Fecha,
    string? HoraInicio,
    string? HoraFin,
    int OdontologoId,
    string Odontologo,
    string Especialidad,
    string? Motivo,
    bool EsProximo,
    bool PuedeCancelar);

/// <summary>Día con franjas libres para reservar en línea.</summary>
public record DiaDisponibleDto(DateOnly Fecha, IReadOnlyList<FranjaLibreDto> Franjas);

/// <summary>Reserva en línea: el paciente sale de la sesión, no del cuerpo.</summary>
public record ReservarTurnoDto(int OdontologoId, DateOnly Fecha, string HoraInicio, string? Motivo);

/// <summary>Turno en la ficha del paciente (vista del personal), sin datos clínicos.</summary>
public record TurnoFichaDto(
    int Id,
    TipoTurno Tipo,
    EstadoTurno Estado,
    DateOnly Fecha,
    string? HoraInicio,
    string? HoraFin,
    int OdontologoId,
    string Odontologo,
    string? Motivo,
    bool EsProximo,
    string? MotivoCancelacion = null,
    int? TurnoOriginalId = null,
    int? ReprogramadoATurnoId = null);
