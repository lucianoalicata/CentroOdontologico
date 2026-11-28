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
/// Abre un adjunto para descargarlo. Pueden usarlo el odontólogo y el administrador.
/// Devuelve el contenido como Stream: quien lo reciba tiene que cerrarlo.
/// </summary>
public class DescargarAdjuntoUseCase
{
    private readonly IArchivoAdjuntoRepository _adjuntos;
    private readonly IAlmacenamientoArchivos _almacenamiento;
    private readonly IUsuarioActual _usuario;

    public DescargarAdjuntoUseCase(
        IArchivoAdjuntoRepository adjuntos,
        IAlmacenamientoArchivos almacenamiento,
        IUsuarioActual usuario)
    {
        _adjuntos = adjuntos;
        _almacenamiento = almacenamiento;
        _usuario = usuario;
    }

    public async Task<ArchivoDescargaDto> EjecutarAsync(int adjuntoId, CancellationToken ct = default)
    {
        PermisosHistoriaClinica.ExigirConsulta(_usuario);
        Guard.IdValido(adjuntoId, "Adjunto");

        var adjunto = await _adjuntos.ObtenerPorIdAsync(adjuntoId, ct)
            ?? throw new NoEncontradoException("el archivo adjunto");

        // Si el archivo no está en el almacenamiento, lanza NoEncontradoException
        var contenido = await _almacenamiento.AbrirLecturaAsync(adjunto.ClaveAlmacenamiento, ct);

        return new ArchivoDescargaDto(contenido, adjunto.NombreOriginal, adjunto.TipoContenido, adjunto.TamanoBytes);
    }
}