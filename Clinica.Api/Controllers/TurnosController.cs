using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;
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
    private readonly HistorialTurnosService _historial;
    private readonly ListarTurnosDePacienteUseCase _turnosDePaciente;
    private readonly ReprogramarTurnoUseCase _reprogramar;

    public TurnosController(
        ConsultarAgendaUseCase consultarAgenda,
        ObtenerTurnoUseCase obtenerTurno,
        IAccionesTurnoService accionesTurno,
        CrearEntreTurnoUseCase crearEntreTurno,
        ProgramarTurnoUseCase programarTurno,
        IDisponibilidadService disponibilidad,
        HistorialTurnosService historial,
        ListarTurnosDePacienteUseCase turnosDePaciente,
        ReprogramarTurnoUseCase reprogramar)
    {
        _reprogramar = reprogramar;
        _historial = historial;
        _turnosDePaciente = turnosDePaciente;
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

    /// <summary>
    /// Historial de turnos del personal, paginado y filtrado por rango de fechas (hasta 92 días),
    /// profesional, paciente, estado y cobertura. El odontólogo solo ve los suyos.
    /// </summary>
    [HttpGet("historial")]
    [Authorize(Policy = Politicas.SoloPersonal)]
    [ProducesResponseType<ResultadoPaginado<TurnoHistorialDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResultadoPaginado<TurnoHistorialDto>>> BuscarHistorial(
        [FromQuery] DateOnly desde,
        [FromQuery] DateOnly hasta,
        [FromQuery] int? odontologoId,
        [FromQuery] string? paciente,
        [FromQuery] EstadoTurno? estado,
        [FromQuery] FiltroCobertura? cobertura,
        [FromQuery] int? obraSocialId,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _historial.BuscarAsync(new FiltroHistorialTurnosDto(
            desde, hasta, odontologoId, paciente, estado, cobertura, obraSocialId, pageIndex, pageSize), ct));

    /// <summary>Detalle administrativo de un turno: prestaciones, cargos y pagos, sin datos clínicos.</summary>
    [HttpGet("{turnoId:int}/detalle-administrativo")]
    [Authorize(Policy = Politicas.SoloPersonal)]
    [ProducesResponseType<TurnoDetalleAdministrativoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TurnoDetalleAdministrativoDto>> ObtenerDetalleAdministrativo(
        int turnoId, CancellationToken ct = default) =>
        Ok(await _historial.ObtenerDetalleAsync(turnoId, ct));

    /// <summary>Turnos de un paciente para su ficha (próximos y anteriores), sin datos clínicos.</summary>
    [HttpGet("/api/pacientes/{pacienteId:int}/turnos")]
    [Authorize(Policy = Politicas.SoloPersonal)]
    [ProducesResponseType<IReadOnlyList<TurnoFichaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TurnoFichaDto>>> ListarDePaciente(
        int pacienteId, CancellationToken ct = default) =>
        Ok(await _turnosDePaciente.EjecutarAsync(pacienteId, ct));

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

    /// <summary>Registra la llegada del paciente a la clínica (turno pendiente del día).</summary>
    [HttpPost("{turnoId:int}/llegada")]
    [Authorize(Policy = Politicas.SoloPersonal)]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TurnoDto>> RegistrarLlegada(int turnoId, CancellationToken ct = default) =>
        Ok(await _accionesTurno.RegistrarLlegadaAsync(turnoId, ct));

    /// <summary>
    /// Reprograma un turno pendiente a otra franja libre. Devuelve el turno nuevo; el original queda
    /// cancelado como "Reprogramado" y ambos quedan vinculados.
    /// </summary>
    [HttpPost("{turnoId:int}/reprogramar")]
    [Authorize(Policy = Politicas.SoloPersonal)]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurnoDto>> Reprogramar(
        int turnoId, ReprogramarTurnoDto dto, CancellationToken ct = default) =>
        Ok(await _reprogramar.EjecutarAsync(turnoId, dto, ct));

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