using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

[ApiController]
[Route("api/turnos")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
public class TurnosController : ControllerBase
{
    private readonly ConsultarAgendaUseCase _consultarAgenda;
    private readonly ObtenerTurnoUseCase _obtenerTurno;
    private readonly IAccionesTurnoService _accionesTurno;
    private readonly CrearEntreTurnoUseCase _crearEntreTurno;
    private readonly ProgramarTurnoUseCase _programarTurno;
    private readonly IDisponibilidadService _disponibilidad;

    public TurnosController(
        ConsultarAgendaUseCase consultarAgenda,
        ObtenerTurnoUseCase obtenerTurno,
        IAccionesTurnoService accionesTurno,
        CrearEntreTurnoUseCase crearEntreTurno,
        ProgramarTurnoUseCase programarTurno,
        IDisponibilidadService disponibilidad)
    {
        _consultarAgenda = consultarAgenda;
        _obtenerTurno = obtenerTurno;
        _accionesTurno = accionesTurno;
        _crearEntreTurno = crearEntreTurno;
        _programarTurno = programarTurno;
        _disponibilidad = disponibilidad;
    }

    [HttpGet("agenda")]
    [ProducesResponseType<AgendaDiaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AgendaDiaDto>> ObtenerAgenda(
        [FromQuery] int odontologoId,
        [FromQuery] DateOnly fecha,
        [FromQuery] bool incluirCancelados = false,
        CancellationToken ct = default)
    {
        var agenda = await _consultarAgenda.EjecutarAsync(odontologoId, fecha, incluirCancelados, ct);
        return Ok(agenda);
    }

    [HttpGet("franjas-libres")]
    [ProducesResponseType<IReadOnlyList<FranjaLibreDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FranjaLibreDto>>> ObtenerFranjasLibres(
        [FromQuery] int odontologoId,
        [FromQuery] DateOnly fecha,
        CancellationToken ct = default)
    {
        var franjas = await _disponibilidad.ObtenerFranjasLibresAsync(odontologoId, fecha, ct);
        return Ok(franjas);
    }

    [HttpPost("programados")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TurnoDto>> CrearProgramado(
        [FromBody] ProgramarTurnoDto dto,
        CancellationToken ct = default)
    {
        var turno = await _programarTurno.EjecutarAsync(dto, ct);
        return CreatedAtAction(nameof(ObtenerAgenda), new { odontologoId = turno.OdontologoId, fecha = turno.Fecha }, turno);
    }

    [HttpPost("entre-turnos")]
    [ProducesResponseType<EntreTurnoCreadoDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EntreTurnoCreadoDto>> CrearEntreTurno(
        [FromBody] CrearEntreTurnoDto dto,
        CancellationToken ct = default)
    {
        var creado = await _crearEntreTurno.EjecutarAsync(dto, ct);
        return CreatedAtAction(nameof(ObtenerAgenda), new { odontologoId = creado.Turno.OdontologoId, fecha = creado.Turno.Fecha }, creado);
    }

    /// <summary>Detalle de un turno con el nombre del paciente (pantalla de atención).</summary>
    [HttpGet("{turnoId:int}")]
    [ProducesResponseType<TurnoAgendaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoAgendaDto>> Obtener(int turnoId, CancellationToken ct = default) =>
        Ok(await _obtenerTurno.EjecutarAsync(turnoId, ct));

    /// <summary>Inicia la atención de un turno del día. Exige paciente vinculado.</summary>
    [HttpPost("{turnoId:int}/iniciar")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoDto>> Iniciar(int turnoId, CancellationToken ct = default) =>
        Ok(await _accionesTurno.IniciarAsync(turnoId, ct));

    /// <summary>Finaliza un turno en curso.</summary>
    [HttpPost("{turnoId:int}/finalizar")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoDto>> Finalizar(int turnoId, CancellationToken ct = default) =>
        Ok(await _accionesTurno.FinalizarAsync(turnoId, ct));

    /// <summary>Vincula una ficha de paciente a un turno (por ejemplo, un entre-turno con datos provisorios).</summary>
    [HttpPost("{turnoId:int}/vincular-paciente")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoDto>> VincularPaciente(
        int turnoId,
        [FromBody] VincularPacienteRequest request,
        CancellationToken ct = default) =>
        Ok(await _accionesTurno.VincularPacienteAsync(turnoId, request.PacienteId, ct));

    [HttpPost("{turnoId:int}/cancelar")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoDto>> Cancelar(
        int turnoId,
        [FromBody] CancelarTurnoRequest request,
        CancellationToken ct = default)
    {
        var turno = await _accionesTurno.CancelarAsync(turnoId, request.Motivo, ct);
        return Ok(turno);
    }

    [HttpPost("{turnoId:int}/ausente")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoDto>> MarcarAusente(
        int turnoId,
        CancellationToken ct = default)
    {
        var turno = await _accionesTurno.MarcarAusenteAsync(turnoId, ct);
        return Ok(turno);
    }
}

public record CancelarTurnoRequest(string Motivo);

public record VincularPacienteRequest(int PacienteId);