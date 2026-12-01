using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Paneles.Dtos;
using Clinica.Aplicacion.Paneles.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>Paneles de inicio por rol: resúmenes de solo lectura del día.</summary>
[ApiController]
[Route("api/paneles")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class PanelesController : ControllerBase
{
    private readonly PanelesService _paneles;

    public PanelesController(PanelesService paneles) => _paneles = paneles;

    /// <summary>
    /// Recepción: turnos del día por profesional, próximas llegadas, atenciones pendientes de facturar
    /// y cobros del día. Sin datos clínicos.
    /// </summary>
    [HttpGet("recepcion")]
    [Authorize(Policy = Politicas.GestionCobros)]
    [ProducesResponseType<PanelRecepcionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PanelRecepcionDto>> ObtenerRecepcion(CancellationToken ct) =>
        Ok(await _paneles.ObtenerRecepcionAsync(ct));

    /// <summary>Odontólogo de la sesión: agenda del día, pacientes recientes y alertas médicas del día.</summary>
    [HttpGet("odontologo")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<PanelOdontologoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PanelOdontologoDto>> ObtenerOdontologo(CancellationToken ct) =>
        Ok(await _paneles.ObtenerOdontologoAsync(ct));

    /// <summary>Indicadores del mes (por defecto, el actual): atendidos, ausentismo, facturado y cobrado.</summary>
    [HttpGet("indicadores")]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType<IndicadoresMesDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IndicadoresMesDto>> ObtenerIndicadores(
        [FromQuery] int? anio, [FromQuery] int? mes, CancellationToken ct = default) =>
        Ok(await _paneles.ObtenerIndicadoresAsync(anio, mes, ct));
}
