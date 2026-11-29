using Clinica.Api.Seguridad;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>Afiliaciones de un paciente a obras sociales y su verificación (simulada).</summary>
[ApiController]
[Authorize(Policy = Politicas.SoloPersonal)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class AfiliacionesController : ControllerBase
{
    private readonly AfiliacionService _afiliaciones;

    public AfiliacionesController(AfiliacionService afiliaciones) => _afiliaciones = afiliaciones;

    [HttpGet("api/pacientes/{pacienteId:int}/afiliaciones")]
    [ProducesResponseType<IReadOnlyList<AfiliacionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AfiliacionDto>>> Listar(int pacienteId, CancellationToken ct) =>
        Ok(await _afiliaciones.ListarPorPacienteAsync(pacienteId, ct));

    /// <summary>Registra la afiliación sin verificar; si existía dada de baja, la reactiva.</summary>
    [HttpPost("api/pacientes/{pacienteId:int}/afiliaciones")]
    [ProducesResponseType<AfiliacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AfiliacionDto>> Registrar(int pacienteId, RegistrarAfiliacionDto dto, CancellationToken ct) =>
        Ok(await _afiliaciones.RegistrarAsync(pacienteId, dto, ct));

    [HttpPut("api/afiliaciones/{afiliacionId:int}")]
    [ProducesResponseType<AfiliacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AfiliacionDto>> Actualizar(int afiliacionId, ActualizarAfiliacionDto dto, CancellationToken ct) =>
        Ok(await _afiliaciones.ActualizarAsync(afiliacionId, dto, ct));

    [HttpDelete("api/afiliaciones/{afiliacionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DarDeBaja(int afiliacionId, CancellationToken ct)
    {
        await _afiliaciones.DarDeBajaAsync(afiliacionId, ct);
        return NoContent();
    }

    /// <summary>Consulta a la obra social si el afiliado está activo y guarda el resultado.</summary>
    [HttpPost("api/afiliaciones/{afiliacionId:int}/verificar")]
    [ProducesResponseType<AfiliacionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AfiliacionDto>> Verificar(int afiliacionId, CancellationToken ct) =>
        Ok(await _afiliaciones.VerificarAsync(afiliacionId, ct));
}
