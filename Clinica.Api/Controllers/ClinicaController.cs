using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Configuracion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>Datos institucionales de la clínica (encabezan documentos, planillas y recordatorios).</summary>
[ApiController]
[Route("api/clinica")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ClinicaController : ControllerBase
{
    private readonly DatosClinicaService _datos;

    public ClinicaController(DatosClinicaService datos) => _datos = datos;

    /// <summary>Datos de la clínica; si todavía no se cargaron, los predeterminados.</summary>
    [HttpGet]
    [ProducesResponseType<DatosClinicaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DatosClinicaDto>> Obtener(CancellationToken ct) => Ok(await _datos.ObtenerAsync(ct));

    /// <summary>Actualiza los datos de la clínica (el CUIT se valida con su dígito verificador).</summary>
    [HttpPut]
    [Authorize(Policy = Politicas.SoloAdministrador)]
    [ProducesResponseType<DatosClinicaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DatosClinicaDto>> Actualizar(DatosClinicaDto dto, CancellationToken ct) =>
        Ok(await _datos.ActualizarAsync(dto, ct));
}
