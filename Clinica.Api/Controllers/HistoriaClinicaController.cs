using Clinica.Api.Seguridad;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.HistoriaClinica.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Historia clínica de un paciente. La consultan el odontólogo y el administrador;
/// solo el odontólogo registra entradas y edita las alertas médicas.
/// </summary>
[ApiController]
[Route("api/pacientes/{pacienteId:int}/historia-clinica")]
[Authorize(Policy = Politicas.ConsultaHistoriaClinica)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class HistoriaClinicaController : ControllerBase
{
    private readonly ObtenerHistoriaClinicaUseCase _obtener;
    private readonly ListarEvolucionUseCase _listarEvolucion;
    private readonly ListarHistorialPrestacionesUseCase _listarPrestaciones;
    private readonly RegistrarEntradaUseCase _registrarEntrada;
    private readonly ActualizarAlertasMedicasUseCase _actualizarAlertas;

    public HistoriaClinicaController(
        ObtenerHistoriaClinicaUseCase obtener,
        ListarEvolucionUseCase listarEvolucion,
        ListarHistorialPrestacionesUseCase listarPrestaciones,
        RegistrarEntradaUseCase registrarEntrada,
        ActualizarAlertasMedicasUseCase actualizarAlertas)
    {
        _obtener = obtener;
        _listarEvolucion = listarEvolucion;
        _listarPrestaciones = listarPrestaciones;
        _registrarEntrada = registrarEntrada;
        _actualizarAlertas = actualizarAlertas;
    }

    /// <summary>Devuelve la historia del paciente (con sus alertas). Si es el primer acceso, la crea.</summary>
    [HttpGet]
    [ProducesResponseType<HistoriaClinicaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HistoriaClinicaDto>> Obtener(int pacienteId, CancellationToken ct) =>
        Ok(await _obtener.EjecutarAsync(pacienteId, ct));

    /// <summary>Evolución: las entradas en orden cronológico (de la más antigua a la más reciente).</summary>
    [HttpGet("evolucion")]
    [ProducesResponseType<IReadOnlyList<EntradaHistoriaClinicaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntradaHistoriaClinicaDto>>> ListarEvolucion(
        int pacienteId, CancellationToken ct) =>
        Ok(await _listarEvolucion.EjecutarAsync(pacienteId, ct));

    /// <summary>Historial de todas las prestaciones realizadas al paciente.</summary>
    [HttpGet("prestaciones")]
    [ProducesResponseType<IReadOnlyList<PrestacionHistorialDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PrestacionHistorialDto>>> ListarPrestaciones(
        int pacienteId, CancellationToken ct) =>
        Ok(await _listarPrestaciones.EjecutarAsync(pacienteId, ct));

    /// <summary>
    /// Registra una entrada con sus prestaciones. El paciente sale de la ruta
    /// (el PacienteId del cuerpo se ignora) y el autor, del usuario logueado.
    /// </summary>
    [HttpPost("entradas")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<EntradaHistoriaClinicaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EntradaHistoriaClinicaDto>> RegistrarEntrada(
        int pacienteId, RegistrarEntradaDto dto, CancellationToken ct)
    {
        var entrada = await _registrarEntrada.EjecutarAsync(dto with { PacienteId = pacienteId }, ct);
        return CreatedAtAction(nameof(ListarEvolucion), new { pacienteId }, entrada);
    }

    /// <summary>Reemplaza las alertas médicas. Texto vacío o null deja la historia sin alertas.</summary>
    [HttpPut("alertas")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<HistoriaClinicaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HistoriaClinicaDto>> ActualizarAlertas(
        int pacienteId, ActualizarAlertasDto dto, CancellationToken ct) =>
        Ok(await _actualizarAlertas.EjecutarAsync(pacienteId, dto, ct));
}
