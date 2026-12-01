using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>Caja del día y pacientes con saldo: información de cobros (secretaría y administrador).</summary>
[ApiController]
[Authorize(Policy = Politicas.GestionCobros)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class CajaController : ControllerBase
{
    private readonly CajaService _caja;

    public CajaController(CajaService caja) => _caja = caja;

    /// <summary>Pagos registrados en el día (hoy si no se indica) con totales por medio de pago.</summary>
    [HttpGet("api/caja")]
    [ProducesResponseType<CajaDiaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CajaDiaDto>> ObtenerCaja([FromQuery] DateOnly? fecha, CancellationToken ct) =>
        Ok(await _caja.ObtenerCajaAsync(fecha, ct));

    /// <summary>Pacientes con saldo pendiente; con <c>soloVencidas</c>, solo los que tienen cuotas vencidas.</summary>
    [HttpGet("api/cuentas/saldos")]
    [ProducesResponseType<IReadOnlyList<SaldoPacienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SaldoPacienteDto>>> ListarSaldos(
        [FromQuery] bool soloVencidas = false, CancellationToken ct = default) =>
        Ok(await _caja.ListarSaldosAsync(soloVencidas, ct));
}
