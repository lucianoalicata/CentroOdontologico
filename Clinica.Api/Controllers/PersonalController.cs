using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>Gestión del personal (odontólogos y secretarías): solo el administrador.</summary>
[ApiController]
[Route("api/personal")]
[Authorize(Policy = Politicas.SoloAdministrador)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class PersonalController : ControllerBase
{
    private readonly PersonalService _personal;

    public PersonalController(PersonalService personal) => _personal = personal;

    /// <summary>Personal activo; con <c>inactivos=true</c>, el dado de baja.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PersonalDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PersonalDto>>> Listar([FromQuery] bool inactivos = false, CancellationToken ct = default) =>
        Ok(await _personal.ListarAsync(inactivos, ct));

    /// <summary>Alta de un odontólogo: cuenta de acceso y perfil con matrícula y especialidad.</summary>
    [HttpPost("odontologos")]
    [ProducesResponseType<PersonalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PersonalDto>> AltaOdontologo(AltaOdontologoDto dto, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await _personal.AltaOdontologoAsync(dto, ct));

    /// <summary>Alta de una secretaría: cuenta de acceso y perfil con legajo.</summary>
    [HttpPost("secretarias")]
    [ProducesResponseType<PersonalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PersonalDto>> AltaSecretaria(AltaSecretariaDto dto, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await _personal.AltaSecretariaAsync(dto, ct));

    /// <summary>Baja lógica: la persona ya no puede ingresar. Un odontólogo con turnos pendientes no se da de baja.</summary>
    [HttpPost("{usuarioId:int}/baja")]
    [ProducesResponseType<PersonalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PersonalDto>> DarDeBaja(int usuarioId, CancellationToken ct) =>
        Ok(await _personal.DarDeBajaAsync(usuarioId, ct));

    [HttpPost("{usuarioId:int}/reactivar")]
    [ProducesResponseType<PersonalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PersonalDto>> Reactivar(int usuarioId, CancellationToken ct) =>
        Ok(await _personal.ReactivarAsync(usuarioId, ct));

    /// <summary>Asigna una contraseña provisoria que el administrador le comunica a la persona.</summary>
    [HttpPost("{usuarioId:int}/restablecer-contrasena")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RestablecerContrasena(int usuarioId, RestablecerContrasenaDto dto, CancellationToken ct)
    {
        await _personal.RestablecerContrasenaAsync(usuarioId, dto, ct);
        return NoContent();
    }
}
