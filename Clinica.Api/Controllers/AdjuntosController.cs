using Clinica.Api.Seguridad;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.HistoriaClinica.Servicios;
using Clinica.Dominio.HistoriaClinica;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

/// <summary>
/// Archivos adjuntos (radiografías, estudios) de las entradas de la historia clínica.
/// Los consultan el odontólogo y el administrador; solo el odontólogo los sube.
/// Los adjuntos son datos clínicos: no hay endpoint para borrarlos.
/// </summary>
[ApiController]
[Route("api/historia-clinica")]
[Authorize(Policy = Politicas.ConsultaHistoriaClinica)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class AdjuntosController : ControllerBase
{
    // Margen sobre el máximo del dominio para los encabezados del formulario multipart.
    // El tamaño real del archivo lo valida ArchivoAdjunto.
    private const long LimiteRequestBytes = ArchivoAdjunto.TamanoMaximoBytes + 1024 * 1024;

    private readonly ListarAdjuntosUseCase _listar;
    private readonly AdjuntarArchivoUseCase _adjuntar;
    private readonly DescargarAdjuntoUseCase _descargar;

    public AdjuntosController(
        ListarAdjuntosUseCase listar,
        AdjuntarArchivoUseCase adjuntar,
        DescargarAdjuntoUseCase descargar)
    {
        _listar = listar;
        _adjuntar = adjuntar;
        _descargar = descargar;
    }

    /// <summary>Adjuntos de una entrada, del más antiguo al más reciente.</summary>
    [HttpGet("entradas/{entradaId:int}/adjuntos")]
    [ProducesResponseType<IReadOnlyList<AdjuntoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdjuntoDto>>> Listar(int entradaId, CancellationToken ct) =>
        Ok(await _listar.EjecutarAsync(entradaId, ct));

    /// <summary>Sube un archivo JPG, PNG o PDF (hasta 10 MB) en el campo "archivo".</summary>
    [HttpPost("entradas/{entradaId:int}/adjuntos")]
    [Authorize(Policy = Politicas.SoloOdontologo)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimiteRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimiteRequestBytes)]
    [ProducesResponseType<AdjuntoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdjuntoDto>> Adjuntar(int entradaId, IFormFile archivo, CancellationToken ct)
    {
        var dto = new AdjuntarArchivoDto(entradaId, archivo.FileName, archivo.ContentType, archivo.Length);

        await using var contenido = archivo.OpenReadStream();
        var adjunto = await _adjuntar.EjecutarAsync(dto, contenido, ct);

        return CreatedAtAction(nameof(Descargar), new { adjuntoId = adjunto.Id }, adjunto);
    }

    /// <summary>Descarga el contenido del archivo con su nombre original.</summary>
    [HttpGet("adjuntos/{adjuntoId:int}/contenido")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Descargar(int adjuntoId, CancellationToken ct)
    {
        var archivo = await _descargar.EjecutarAsync(adjuntoId, ct);

        // File(...) cierra el Stream al terminar de enviarlo
        return File(archivo.Contenido, archivo.TipoContenido, archivo.NombreOriginal);
    }
}
