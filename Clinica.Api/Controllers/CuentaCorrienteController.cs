using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Cuenta corriente del paciente. El personal consulta y factura atenciones; los cobros
/// (pagos, cuotas, cargos manuales y anulaciones) son de la secretaría y el administrador.
/// </summary>
[ApiController]
[Authorize(Policy = Politicas.SoloPersonal)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class CuentaCorrienteController : ControllerBase
{
    private readonly CuentaCorrienteService _cuenta;

    public CuentaCorrienteController(CuentaCorrienteService cuenta) => _cuenta = cuenta;

    [HttpGet("api/pacientes/{pacienteId:int}/cuenta-corriente")]
    [ProducesResponseType<CuentaCorrienteDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CuentaCorrienteDto>> Obtener(int pacienteId, CancellationToken ct) =>
        Ok(await _cuenta.ObtenerCuentaCorrienteAsync(pacienteId, ct));

    /// <summary>Atenciones con prestaciones que todavía no se facturaron.</summary>
    [HttpGet("api/pacientes/{pacienteId:int}/atenciones-pendientes")]
    [ProducesResponseType<IReadOnlyList<AtencionPendienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AtencionPendienteDto>>> AtencionesPendientes(int pacienteId, CancellationToken ct) =>
        Ok(await _cuenta.ListarAtencionesPendientesAsync(pacienteId, ct));

    /// <summary>Factura una atención, particular o con la afiliación indicada (debe estar verificada).</summary>
    [HttpPost("api/cargos/atencion")]
    [ProducesResponseType<CargoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CargoDto>> GenerarDeAtencion(GenerarCargoDeAtencionDto dto, CancellationToken ct) =>
        Ok(await _cuenta.GenerarCargoDeAtencionAsync(dto, ct));

    [HttpPost("api/pacientes/{pacienteId:int}/cargos")]
    [Authorize(Policy = Politicas.GestionCobros)]
    [ProducesResponseType<CargoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CargoDto>> CrearManual(int pacienteId, CrearCargoManualDto dto, CancellationToken ct) =>
        Ok(await _cuenta.CrearCargoManualAsync(pacienteId, dto, ct));

    [HttpPost("api/cargos/{cargoId:int}/cuotas")]
    [Authorize(Policy = Politicas.GestionCobros)]
    [ProducesResponseType<CargoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CargoDto>> Financiar(int cargoId, FinanciarCargoDto dto, CancellationToken ct) =>
        Ok(await _cuenta.FinanciarAsync(cargoId, dto, ct));

    [HttpPost("api/cargos/{cargoId:int}/pagos")]
    [Authorize(Policy = Politicas.GestionCobros)]
    [ProducesResponseType<CargoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CargoDto>> RegistrarPago(int cargoId, RegistrarPagoDto dto, CancellationToken ct) =>
        Ok(await _cuenta.RegistrarPagoAsync(cargoId, dto, ct));

    [HttpPost("api/cargos/{cargoId:int}/anular")]
    [Authorize(Policy = Politicas.GestionCobros)]
    [ProducesResponseType<CargoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CargoDto>> Anular(int cargoId, AnularCargoDto dto, CancellationToken ct) =>
        Ok(await _cuenta.AnularAsync(cargoId, dto, ct));
}
