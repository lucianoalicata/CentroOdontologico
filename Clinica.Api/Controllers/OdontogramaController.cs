using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Servicios;
using Clinica.Dominio.Odontograma;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

[ApiController]
[Route("api/odontograma")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
public class OdontogramaController : ControllerBase
{
    private readonly ObtenerOdontogramaUseCase _obtenerOdontograma;
    private readonly RegistrarEstadoPiezaUseCase _registrarEstadoPieza;
    private readonly CerrarOdontogramaInicialUseCase _cerrarOdontogramaInicial;
    private readonly ObtenerHistorialPiezaUseCase _obtenerHistorialPieza;
    private readonly ListarCondicionesDentalesUseCase _listarCondiciones;
    private readonly QuitarEstadoPiezaUseCase _quitarEstadoPieza;

    public OdontogramaController(
        ObtenerOdontogramaUseCase obtenerOdontograma,
        RegistrarEstadoPiezaUseCase registrarEstadoPieza,
        CerrarOdontogramaInicialUseCase cerrarOdontogramaInicial,
        ObtenerHistorialPiezaUseCase obtenerHistorialPieza,
        ListarCondicionesDentalesUseCase listarCondiciones,
        QuitarEstadoPiezaUseCase quitarEstadoPieza)
    {
        _quitarEstadoPieza = quitarEstadoPieza;
        _obtenerOdontograma = obtenerOdontograma;
        _registrarEstadoPieza = registrarEstadoPieza;
        _cerrarOdontogramaInicial = cerrarOdontogramaInicial;
        _obtenerHistorialPieza = obtenerHistorialPieza;
        _listarCondiciones = listarCondiciones;
    }

    /// <summary>Catálogo de condiciones dentales activas (para resolver el id por código).</summary>
    [HttpGet("condiciones")]
    [Authorize(Policy = Politicas.ConsultaHistoriaClinica)]
    [ProducesResponseType<IReadOnlyList<CondicionDentalDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CondicionDentalDto>>> ListarCondiciones(CancellationToken ct = default) =>
        Ok(await _listarCondiciones.EjecutarAsync(ct));

    /// <summary>
    /// Obtiene el odontograma inicial o evolutivo de un paciente. Con <c>hasta</c> (AAAA-MM-DD)
    /// devuelve cómo estaba al final de ese día, en modo lectura.
    /// </summary>
    [HttpGet("pacientes/{pacienteId:int}")]
    [Authorize(Policy = Politicas.ConsultaHistoriaClinica)]
    [ProducesResponseType<OdontogramaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OdontogramaDto>> Obtener(
        int pacienteId,
        [FromQuery] TipoOdontograma tipo = TipoOdontograma.Inicial,
        [FromQuery] DateOnly? hasta = null,
        CancellationToken ct = default)
    {
        var resultado = await _obtenerOdontograma.EjecutarAsync(pacienteId, tipo, ct, hasta);
        return Ok(resultado);
    }

    /// <summary>
    /// Registra el estado de una pieza dental (y superficie opcional) en el odontograma.
    /// La superficie viaja por nombre (Vestibular, Palatina, Lingual, Mesial, Distal, Oclusal, Incisal)
    /// y debe existir en la pieza.
    /// </summary>
    [HttpPost("pacientes/{pacienteId:int}/piezas/estados")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<OdontogramaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OdontogramaDto>> RegistrarEstadoPieza(
        int pacienteId,
        [FromBody] RegistrarEstadoPiezaRequest request,
        CancellationToken ct = default)
    {
        var dto = new RegistrarEstadoPiezaDto(
            PacienteId: pacienteId,
            TipoOdontograma: request.TipoOdontograma,
            CodigoFdi: request.CodigoFdi,
            CondicionDentalId: request.CondicionDentalId,
            Etapa: request.Etapa,
            Superficie: request.Superficie,
            Observaciones: request.Observaciones,
            EntradaHistoriaClinicaId: request.EntradaHistoriaClinicaId);

        var resultado = await _registrarEstadoPieza.EjecutarAsync(dto, ct);
        return Ok(resultado);
    }

    /// <summary>Quita un registro cargado por error en el odontograma inicial abierto.</summary>
    [HttpDelete("pacientes/{pacienteId:int}/inicial/piezas/{codigoFdi:int}/estados/{estadoPiezaId:int}")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<OdontogramaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OdontogramaDto>> QuitarEstadoPieza(
        int pacienteId,
        int codigoFdi,
        int estadoPiezaId,
        CancellationToken ct = default) =>
        Ok(await _quitarEstadoPieza.EjecutarAsync(new QuitarEstadoPiezaDto(pacienteId, codigoFdi, estadoPiezaId), ct));

    /// <summary>Cierra el odontograma inicial de un paciente y lo vuelve inmutable.</summary>
    [HttpPost("pacientes/{pacienteId:int}/inicial/cerrar")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [ProducesResponseType<OdontogramaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OdontogramaDto>> CerrarInicial(
        int pacienteId,
        CancellationToken ct = default)
    {
        var resultado = await _cerrarOdontogramaInicial.EjecutarAsync(
            new CerrarOdontogramaInicialDto(pacienteId), ct);

        return Ok(resultado);
    }

    /// <summary>Devuelve el historial de estados registrados para una pieza en notación FDI.</summary>
    [HttpGet("pacientes/{pacienteId:int}/piezas/{codigoFdi:int}/historial")]
    [Authorize(Policy = Politicas.ConsultaHistoriaClinica)]
    [ProducesResponseType<IReadOnlyList<HistorialPiezaItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HistorialPiezaItemDto>>> ObtenerHistorialPieza(
        int pacienteId,
        int codigoFdi,
        CancellationToken ct = default)
    {
        var historial = await _obtenerHistorialPieza.EjecutarAsync(pacienteId, codigoFdi, ct);
        return Ok(historial);
    }
}

public record RegistrarEstadoPiezaRequest(
    TipoOdontograma TipoOdontograma,
    int CodigoFdi,
    int CondicionDentalId,
    EtapaPieza Etapa,
    SuperficieDental? Superficie = null,
    string? Observaciones = null,
    int? EntradaHistoriaClinicaId = null
);