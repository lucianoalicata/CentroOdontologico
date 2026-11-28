using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Aplicacion.Turnos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;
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
    private readonly IHorarioDisponibleRepository _horarios;
    private readonly IUnitOfWork _unitOfWork;

    public OdontologosController(
        ListarOdontologosActivosUseCase listarActivos,
        IHorarioDisponibleRepository horarios,
        IUnitOfWork unitOfWork)
    {
        _listarActivos = listarActivos;
        _horarios = horarios;
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OdontologoActivoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OdontologoActivoDto>>> ListarActivos(CancellationToken ct) =>
        Ok(await _listarActivos.EjecutarAsync(ct));

    [HttpGet("{odontologoId:int}/horarios")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarHorarios(int odontologoId, CancellationToken ct)
    {
        Guard.IdValido(odontologoId, "Odontólogo");

        var horarios = await _horarios.ListarPorOdontologoAsync(odontologoId, ct);
        var resultado = horarios.Select(h => new
        {
            h.Id,
            h.OdontologoId,
            h.DiaSemana,
            HoraInicio = TurnoMapeo.AHoraTexto(h.HoraInicio),
            HoraFin = TurnoMapeo.AHoraTexto(h.HoraFin),
            h.DuracionTurnoMinutos
        });

        return Ok(resultado);
    }

    [HttpPost("{odontologoId:int}/horarios")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CrearHorario(
        int odontologoId,
        [FromBody] CrearHorarioDisponibleRequest request,
        CancellationToken ct)
    {
        Guard.IdValido(odontologoId, "Odontólogo");

        var horaInicio = TurnoMapeo.LeerHora(request.HoraInicio, "La hora de inicio");
        var horaFin = TurnoMapeo.LeerHora(request.HoraFin, "La hora de fin");

        var existentes = await _horarios.ListarPorOdontologoAsync(odontologoId, ct);
        var nuevo = new HorarioDisponible(
            odontologoId,
            request.DiaSemana,
            horaInicio,
            horaFin,
            request.DuracionTurnoMinutos);

        nuevo.ValidarQueNoSeSolapaCon(existentes);

        await _horarios.AgregarAsync(nuevo, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            nuevo.Id,
            nuevo.OdontologoId,
            nuevo.DiaSemana,
            HoraInicio = TurnoMapeo.AHoraTexto(nuevo.HoraInicio),
            HoraFin = TurnoMapeo.AHoraTexto(nuevo.HoraFin),
            nuevo.DuracionTurnoMinutos
        });
    }
}

public record CrearHorarioDisponibleRequest(
    DiaSemana DiaSemana,
    string HoraInicio,
    string HoraFin,
    int DuracionTurnoMinutos);