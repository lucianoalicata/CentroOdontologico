using Clinica.Api.Seguridad;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Presentaciones mensuales a obras sociales (secretaría y administrador): planilla para el
/// Círculo Odontológico o carga en el portal, presentación y resultado por prestación.
/// </summary>
[ApiController]
[Route("api/presentaciones")]
[Authorize(Policy = Politicas.GestionCobros)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class PresentacionesController : ControllerBase
{
    private readonly PresentacionService _presentaciones;

    public PresentacionesController(PresentacionService presentaciones) => _presentaciones = presentaciones;

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PresentacionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PresentacionDto>>> Listar([FromQuery] int? obraSocialId, CancellationToken ct) =>
        Ok(await _presentaciones.ListarAsync(obraSocialId, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<PresentacionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PresentacionDto>> Obtener(int id, CancellationToken ct) =>
        Ok(await _presentaciones.ObtenerAsync(id, ct));

    /// <summary>Crea la presentación del mes o suma a la abierta las prestaciones cubiertas nuevas.</summary>
    [HttpPost("armar")]
    [ProducesResponseType<PresentacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PresentacionDto>> Armar(ArmarPresentacionDto dto, CancellationToken ct) =>
        Ok(await _presentaciones.ArmarAsync(dto, ct));

    [HttpPost("{id:int}/items/{itemCargoId:int}/cargado-en-portal")]
    [ProducesResponseType<PresentacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PresentacionDto>> MarcarCargado(
        int id, int itemCargoId, MarcarCargadoEnPortalDto dto, CancellationToken ct) =>
        Ok(await _presentaciones.MarcarCargadoEnPortalAsync(id, itemCargoId, dto, ct));

    [HttpPost("{id:int}/presentar")]
    [ProducesResponseType<PresentacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PresentacionDto>> Presentar(int id, CancellationToken ct) =>
        Ok(await _presentaciones.PresentarAsync(id, ct));

    [HttpPost("{id:int}/items/{itemCargoId:int}/resultado")]
    [ProducesResponseType<PresentacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PresentacionDto>> RegistrarResultado(
        int id, int itemCargoId, RegistrarResultadoItemDto dto, CancellationToken ct) =>
        Ok(await _presentaciones.RegistrarResultadoAsync(id, itemCargoId, dto, ct));
}
