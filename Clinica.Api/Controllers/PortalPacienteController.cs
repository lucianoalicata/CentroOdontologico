using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Portal del paciente. Todas las operaciones actúan sobre el paciente de la sesión: el id de
/// perfil sale del token y nunca de la solicitud (lo resuelven los casos de uso).
/// </summary>
[ApiController]
[Route("api/portal")]
[Authorize(Policy = Politicas.SoloPaciente)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class PortalPacienteController : ControllerBase
{
    private readonly TurnosPacienteService _turnos;
    private readonly ListarOdontologosActivosUseCase _odontologos;

    public PortalPacienteController(TurnosPacienteService turnos, ListarOdontologosActivosUseCase odontologos)
    {
        _turnos = turnos;
        _odontologos = odontologos;
    }

    // ---------- Turnos ----------

    /// <summary>Profesionales activos, para elegir con quién reservar (con su especialidad).</summary>
    [HttpGet("odontologos")]
    [ProducesResponseType<IReadOnlyList<OdontologoActivoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OdontologoActivoDto>>> ListarOdontologos(CancellationToken ct) =>
        Ok(await _odontologos.EjecutarAsync(ct));

    /// <summary>Días con franjas libres para reservar en línea (hasta 14 días desde la fecha indicada).</summary>
    [HttpGet("odontologos/{odontologoId:int}/disponibilidad")]
    [ProducesResponseType<IReadOnlyList<DiaDisponibleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DiaDisponibleDto>>> ConsultarDisponibilidad(
        int odontologoId,
        [FromQuery] DateOnly? desde,
        [FromQuery] int dias = 7,
        CancellationToken ct = default) =>
        Ok(await _turnos.ConsultarDisponibilidadAsync(odontologoId, desde, dias, ct));

    /// <summary>Turnos del paciente: próximos primero y después los anteriores.</summary>
    [HttpGet("turnos")]
    [ProducesResponseType<IReadOnlyList<TurnoPacienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TurnoPacienteDto>>> ListarTurnos(CancellationToken ct) =>
        Ok(await _turnos.ListarMisTurnosAsync(ct));

    /// <summary>Reserva un turno en una franja libre (al menos 2 horas antes y hasta 3 pendientes).</summary>
    [HttpPost("turnos")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TurnoDto>> Reservar(ReservarTurnoDto dto, CancellationToken ct)
    {
        var turno = await _turnos.ReservarAsync(dto, ct);
        return CreatedAtAction(nameof(ListarTurnos), null, turno);
    }

    /// <summary>Cancela un turno propio con al menos 24 horas de anticipación.</summary>
    [HttpPost("turnos/{turnoId:int}/cancelar")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurnoDto>> Cancelar(
        int turnoId, [FromBody] CancelarTurnoPortalRequest? request, CancellationToken ct) =>
        Ok(await _turnos.CancelarAsync(turnoId, request?.Motivo, ct));
}

public record CancelarTurnoPortalRequest(string? Motivo);
