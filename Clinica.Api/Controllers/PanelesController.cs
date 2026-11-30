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
}
