using Clinica.Api.Seguridad;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Obras sociales con las que trabaja la clínica. El personal las consulta; el administrador
/// las da de alta, las edita, las da de baja y las reactiva.
/// </summary>
[ApiController]
[Route("api/obras-sociales")]
[Authorize(Policy = Politicas.SoloPersonal)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class ObrasSocialesController : ControllerBase
{
    private readonly ObraSocialService _obrasSociales;

    public ObrasSocialesController(ObraSocialService obrasSociales) => _obrasSociales = obrasSociales;

    /// <summary>Obras sociales activas.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ObraSocialDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ObraSocialDto>>> Listar(CancellationToken ct) =>
        Ok(await _obrasSociales.ListarAsync(incluirInactivas: false, ct));

    /// <summary>Todas, incluidas las dadas de baja (solo administrador).</summary>
    [HttpGet("todas")]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType<IReadOnlyList<ObraSocialDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ObraSocialDto>>> ListarTodas(CancellationToken ct) =>
        Ok(await _obrasSociales.ListarAsync(incluirInactivas: true, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ObraSocialDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ObraSocialDto>> Obtener(int id, CancellationToken ct) =>
        Ok(await _obrasSociales.ObtenerAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType<ObraSocialDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ObraSocialDto>> Crear(CrearObraSocialDto dto, CancellationToken ct)
    {
        var creada = await _obrasSociales.CrearAsync(dto, ct);
        return CreatedAtAction(nameof(Obtener), new { id = creada.Id }, creada);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType<ObraSocialDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ObraSocialDto>> Actualizar(int id, ActualizarObraSocialDto dto, CancellationToken ct) =>
        Ok(await _obrasSociales.ActualizarAsync(id, dto, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DarDeBaja(int id, CancellationToken ct)
    {
        await _obrasSociales.DarDeBajaAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType<ObraSocialDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ObraSocialDto>> Reactivar(int id, CancellationToken ct) =>
        Ok(await _obrasSociales.ReactivarAsync(id, ct));
}
