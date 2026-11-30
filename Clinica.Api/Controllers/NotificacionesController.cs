using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Notificaciones.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

[ApiController]
[Route("api/notificaciones")]
[Authorize(Policy = Politicas.SoloAdministrador)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class NotificacionesController : ControllerBase
{
    private readonly EnviarRecordatoriosUseCase _recordatorios;

    public NotificacionesController(EnviarRecordatoriosUseCase recordatorios) => _recordatorios = recordatorios;

    /// <summary>Envía el recordatorio de los turnos pendientes de mañana (hoy, al registro de la aplicación).</summary>
    [HttpPost("recordatorios")]
    [ProducesResponseType<ResultadoRecordatoriosDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ResultadoRecordatoriosDto>> EnviarRecordatorios(CancellationToken ct) =>
        Ok(await _recordatorios.EjecutarAsync(ct));
}
