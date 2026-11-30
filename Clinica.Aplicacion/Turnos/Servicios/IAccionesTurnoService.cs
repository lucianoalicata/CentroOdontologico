using Clinica.Aplicacion.Turnos.Dtos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>Acciones sobre un turno ya creado (programado o entre-turno).</summary>
public interface IAccionesTurnoService
{
    Task<TurnoDto> CancelarAsync(int turnoId, string motivo, CancellationToken ct = default);
    Task<TurnoDto> IniciarAsync(int turnoId, CancellationToken ct = default);
    Task<TurnoDto> FinalizarAsync(int turnoId, CancellationToken ct = default);
    /// <summary>Registra la llegada del paciente a la clínica (turno pendiente del día).</summary>
    Task<TurnoDto> RegistrarLlegadaAsync(int turnoId, CancellationToken ct = default);
    Task<TurnoDto> MarcarAusenteAsync(int turnoId, CancellationToken ct = default);
    Task<TurnoDto> VincularPacienteAsync(int turnoId, int pacienteId, CancellationToken ct = default);
}
