using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Dtos;

/// <summary>Franja semanal de atención. Las horas viajan como "HH:mm".</summary>
public record HorarioDisponibleDto(
    int Id,
    int OdontologoId,
    DiaSemana DiaSemana,
    string HoraInicio,
    string HoraFin,
    int DuracionTurnoMinutos);

public record GuardarHorarioDto(
    DiaSemana DiaSemana,
    string HoraInicio,
    string HoraFin,
    int DuracionTurnoMinutos);
