using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

[ApiController]
[Route("api/odontologos")]
[Authorize(Policy = Politicas.SoloPersonal)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class OdontologosController : ControllerBase
{
    private readonly ListarOdontologosActivosUseCase _listarActivos;
    private readonly HorariosService _horariosService;

    public OdontologosController(
        ListarOdontologosActivosUseCase listarActivos,
        HorariosService horariosService)
    {
        _listarActivos = listarActivos;
        _horariosService = horariosService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OdontologoActivoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OdontologoActivoDto>>> ListarActivos(CancellationToken ct) =>
        Ok(await _listarActivos.EjecutarAsync(ct));

    [HttpGet("{odontologoId:int}/horarios")]
    [ProducesResponseType<IReadOnlyList<HorarioDisponibleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HorarioDisponibleDto>>> ListarHorarios(int odontologoId, CancellationToken ct) =>
        Ok(await _horariosService.ListarAsync(odontologoId, ct));

    [HttpPost("{odontologoId:int}/horarios")]
    [ProducesResponseType<HorarioDisponibleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HorarioDisponibleDto>> CrearHorario(
        int odontologoId, [FromBody] GuardarHorarioDto request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await _horariosService.CrearAsync(odontologoId, request, ct));

    [HttpPut("{odontologoId:int}/horarios/{horarioId:int}")]
    [ProducesResponseType<HorarioDisponibleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HorarioDisponibleDto>> ActualizarHorario(
        int odontologoId, int horarioId, [FromBody] GuardarHorarioDto request, CancellationToken ct) =>
        Ok(await _horariosService.ActualizarAsync(odontologoId, horarioId, request, ct));

    /// <summary>Da de baja una franja. Los turnos ya reservados se mantienen.</summary>
    [HttpDelete("{odontologoId:int}/horarios/{horarioId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarHorario(int odontologoId, int horarioId, CancellationToken ct)
    {
        await _horariosService.EliminarAsync(odontologoId, horarioId, ct);
        return NoContent();
    }
}
