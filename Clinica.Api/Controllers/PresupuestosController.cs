using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>Presupuestos: los arma el odontólogo; el personal registra si el paciente los acepta o rechaza.</summary>
[ApiController]
[Authorize(Policy = Politicas.SoloPersonal)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class PresupuestosController : ControllerBase
{
    private readonly PresupuestoService _presupuestos;

    public PresupuestosController(PresupuestoService presupuestos) => _presupuestos = presupuestos;

    [HttpGet("api/pacientes/{pacienteId:int}/presupuestos")]
    [ProducesResponseType<IReadOnlyList<PresupuestoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PresupuestoDto>>> Listar(int pacienteId, CancellationToken ct) =>
        Ok(await _presupuestos.ListarPorPacienteAsync(pacienteId, ct));

    [HttpPost("api/pacientes/{pacienteId:int}/presupuestos")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<PresupuestoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PresupuestoDto>> Crear(int pacienteId, CrearPresupuestoDto dto, CancellationToken ct) =>
        Ok(await _presupuestos.CrearAsync(pacienteId, dto, ct));

    /// <summary>Acepta el presupuesto y genera el cargo (particular o con cobertura) y, si se pide, las cuotas.</summary>
    [HttpPost("api/presupuestos/{presupuestoId:int}/aceptar")]
    [ProducesResponseType<CargoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CargoDto>> Aceptar(int presupuestoId, AceptarPresupuestoDto dto, CancellationToken ct) =>
        Ok(await _presupuestos.AceptarAsync(presupuestoId, dto, ct));

    [HttpPost("api/presupuestos/{presupuestoId:int}/rechazar")]
    [ProducesResponseType<PresupuestoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PresupuestoDto>> Rechazar(int presupuestoId, CancellationToken ct) =>
        Ok(await _presupuestos.RechazarAsync(presupuestoId, ct));
}
