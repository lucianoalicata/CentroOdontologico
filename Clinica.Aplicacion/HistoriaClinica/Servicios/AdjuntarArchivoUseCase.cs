using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.HistoriaClinica.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Dominio.Comun;
using Clinica.Dominio.HistoriaClinica;

namespace Clinica.Aplicacion.HistoriaClinica.Servicios;

/// <summary>
/// Adjunta un archivo (radiografía, estudio) a una entrada de la historia clínica.
/// Solo un odontólogo. Se valida el archivo antes de escribirlo; si después falla el
/// registro en la base, se borra el archivo para no dejarlo huérfano.
/// </summary>
public class AdjuntarArchivoUseCase
{
    private readonly IHistoriaClinicaRepository _historias;
    private readonly IArchivoAdjuntoRepository _adjuntos;
    private readonly IAlmacenamientoArchivos _almacenamiento;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;

    public AdjuntarArchivoUseCase(
        IHistoriaClinicaRepository historias,
        IArchivoAdjuntoRepository adjuntos,
        IAlmacenamientoArchivos almacenamiento,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork)
    {
        _historias = historias;
        _adjuntos = adjuntos;
        _almacenamiento = almacenamiento;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
    }

    public async Task<AdjuntoDto> EjecutarAsync(AdjuntarArchivoDto dto, Stream contenido, CancellationToken ct = default)
    {
        PermisosHistoriaClinica.ExigirOdontologo(_usuario);
        Guard.IdValido(dto.EntradaId, "Entrada de historia clínica");

        // Se rechaza antes de escribir nada en el almacenamiento
        ArchivoAdjunto.Validar(dto.NombreOriginal, dto.TipoContenido, dto.TamanoBytes);

        var entrada = await _historias.ObtenerEntradaPorIdAsync(dto.EntradaId, ct)
            ?? throw new NoEncontradoException("la entrada de la historia clínica");

        var clave = await _almacenamiento.GuardarAsync(contenido, dto.NombreOriginal, ct);
        try
        {
            var adjunto = new ArchivoAdjunto(
                entrada.Id,
                dto.NombreOriginal,
                dto.TipoContenido,
                dto.TamanoBytes,
                clave,
                _usuario.UsuarioId);

            await _adjuntos.AgregarAsync(adjunto, ct);
            await _unitOfWork.GuardarCambiosAsync(ct);
            return AdjuntoMapeo.ADto(adjunto);
        }
        catch
        {
            // Si falla el registro, no queda el archivo huérfano. Se informa el error original.
            try { await _almacenamiento.EliminarAsync(clave, CancellationToken.None); }
            catch { /* no se pisa el error original */ }
            throw;
        }
    }
}