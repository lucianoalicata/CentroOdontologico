using Clinica.Api.Seguridad;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.HistoriaClinica.Servicios;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Servicios;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Aplicacion.Pagos.Servicios;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Odontograma;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Portal del paciente. Todas las operaciones actúan sobre el paciente de la sesión: el id de
/// perfil sale del token y nunca de la solicitud (lo resuelven los casos de uso).
/// </summary>
[ApiController]
[Route("api/portal")]
[Authorize(Policy = Politicas.SoloPaciente)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class PortalPacienteController : ControllerBase
{
    private readonly TurnosPacienteService _turnos;
    private readonly ListarOdontologosActivosUseCase _odontologos;
    private readonly ListarAtencionesPacienteUseCase _atenciones;
    private readonly OdontogramaPacienteService _odontograma;
    private readonly CuentaPacienteService _cuenta;
    private readonly CoberturaPacienteUseCase _cobertura;
    private readonly MisDatosService _misDatos;

    public PortalPacienteController(
        TurnosPacienteService turnos,
        ListarOdontologosActivosUseCase odontologos,
        ListarAtencionesPacienteUseCase atenciones,
        OdontogramaPacienteService odontograma,
        CuentaPacienteService cuenta,
        CoberturaPacienteUseCase cobertura,
        MisDatosService misDatos)
    {
        _turnos = turnos;
        _odontologos = odontologos;
        _atenciones = atenciones;
        _odontograma = odontograma;
        _cuenta = cuenta;
        _cobertura = cobertura;
        _misDatos = misDatos;
    }

    // ---------- Turnos ----------

    /// <summary>Profesionales activos, para elegir con quién reservar (con su especialidad).</summary>
    [HttpGet("odontologos")]
    [ProducesResponseType<IReadOnlyList<OdontologoActivoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OdontologoActivoDto>>> ListarOdontologos(CancellationToken ct) =>
        Ok(await _odontologos.EjecutarAsync(ct));

    /// <summary>Días con franjas libres para reservar en línea (hasta 14 días desde la fecha indicada).</summary>
    [HttpGet("odontologos/{odontologoId:int}/disponibilidad")]
    [ProducesResponseType<IReadOnlyList<DiaDisponibleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DiaDisponibleDto>>> ConsultarDisponibilidad(
        int odontologoId,
        [FromQuery] DateOnly? desde,
        [FromQuery] int dias = 7,
        CancellationToken ct = default) =>
        Ok(await _turnos.ConsultarDisponibilidadAsync(odontologoId, desde, dias, ct));

    /// <summary>Turnos del paciente: próximos primero y después los anteriores.</summary>
    [HttpGet("turnos")]
    [ProducesResponseType<IReadOnlyList<TurnoPacienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TurnoPacienteDto>>> ListarTurnos(CancellationToken ct) =>
        Ok(await _turnos.ListarMisTurnosAsync(ct));

    /// <summary>Reserva un turno en una franja libre (al menos 2 horas antes y hasta 3 pendientes).</summary>
    [HttpPost("turnos")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TurnoDto>> Reservar(ReservarTurnoDto dto, CancellationToken ct)
    {
        var turno = await _turnos.ReservarAsync(dto, ct);
        return CreatedAtAction(nameof(ListarTurnos), null, turno);
    }

    /// <summary>Cancela un turno propio con al menos 24 horas de anticipación.</summary>
    [HttpPost("turnos/{turnoId:int}/cancelar")]
    [ProducesResponseType<TurnoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurnoDto>> Cancelar(
        int turnoId, [FromBody] CancelarTurnoPortalRequest? request, CancellationToken ct) =>
        Ok(await _turnos.CancelarAsync(turnoId, request?.Motivo, ct));

    // ---------- Salud bucal ----------

    /// <summary>Atenciones anteriores (de la más reciente), con profesional, prestaciones y observaciones.</summary>
    [HttpGet("atenciones")]
    [ProducesResponseType<IReadOnlyList<EntradaHistoriaClinicaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntradaHistoriaClinicaDto>>> ListarAtenciones(CancellationToken ct) =>
        Ok(await _atenciones.EjecutarAsync(ct));

    /// <summary>
    /// Odontograma inicial o evolutivo en modo lectura; con <c>hasta</c>, tal como quedó al final de ese
    /// día. 204 si todavía no se cargó.
    /// </summary>
    [HttpGet("odontograma")]
    [ProducesResponseType<OdontogramaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OdontogramaDto?>> ObtenerOdontograma(
        [FromQuery] TipoOdontograma tipo = TipoOdontograma.Inicial,
        [FromQuery] DateOnly? hasta = null,
        CancellationToken ct = default) =>
        Ok(await _odontograma.ObtenerAsync(tipo, hasta, ct));

    /// <summary>Historial de una pieza propia (inicial y evolutivo), del registro más reciente al más antiguo.</summary>
    [HttpGet("odontograma/piezas/{codigoFdi:int}/historial")]
    [ProducesResponseType<IReadOnlyList<HistorialPiezaItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<HistorialPiezaItemDto>>> ObtenerHistorialPieza(
        int codigoFdi, CancellationToken ct) =>
        Ok(await _odontograma.HistorialPiezaAsync(codigoFdi, ct));

    /// <summary>Registros del odontograma hechos en cada atención, agrupados por entrada de historia clínica.</summary>
    [HttpGet("odontograma/cambios-por-atencion")]
    [ProducesResponseType<IReadOnlyList<CambiosOdontogramaAtencionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CambiosOdontogramaAtencionDto>>> ListarCambiosPorAtencion(
        CancellationToken ct) =>
        Ok(await _odontograma.CambiosPorAtencionAsync(ct));

    // ---------- Cuenta y cobertura ----------

    /// <summary>Estado de cuenta: cargos vigentes (saldados y pendientes), cuotas, pagos y saldo.</summary>
    [HttpGet("cuenta")]
    [ProducesResponseType<CuentaPacienteDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CuentaPacienteDto>> ObtenerCuenta(CancellationToken ct) =>
        Ok(await _cuenta.ObtenerAsync(ct));

    /// <summary>Inicia el pago en línea del saldo de un cargo. Responde 400 mientras no haya pasarela habilitada.</summary>
    [HttpPost("cargos/{cargoId:int}/pago-en-linea")]
    [ProducesResponseType<IntencionPagoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IntencionPagoDto>> IniciarPagoEnLinea(int cargoId, CancellationToken ct) =>
        Ok(await _cuenta.IniciarPagoEnLineaAsync(cargoId, ct));

    /// <summary>Obras sociales del paciente con número de afiliado y estado de verificación.</summary>
    [HttpGet("cobertura")]
    [ProducesResponseType<IReadOnlyList<AfiliacionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AfiliacionDto>>> ListarCobertura(CancellationToken ct) =>
        Ok(await _cobertura.EjecutarAsync(ct));

    // ---------- Mis datos ----------

    /// <summary>Datos de la cuenta: los de la ficha (los mantiene la clínica), el teléfono y el email.</summary>
    [HttpGet("mis-datos")]
    [ProducesResponseType<MisDatosDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MisDatosDto>> ObtenerMisDatos(CancellationToken ct) =>
        Ok(await _misDatos.ObtenerAsync(ct));

    /// <summary>Cambia el teléfono y el email; cambiar el email exige la contraseña actual.</summary>
    [HttpPut("mis-datos/contacto")]
    [ProducesResponseType<MisDatosDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MisDatosDto>> ActualizarContacto(ActualizarContactoDto dto, CancellationToken ct) =>
        Ok(await _misDatos.ActualizarContactoAsync(dto, ct));

    /// <summary>Cambia la contraseña: exige la actual y la nueva cumple la política de contraseñas.</summary>
    [HttpPost("mis-datos/contrasena")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaDto dto, CancellationToken ct)
    {
        await _misDatos.CambiarContrasenaAsync(dto, ct);
        return NoContent();
    }
}

public record CancelarTurnoPortalRequest(string? Motivo);
