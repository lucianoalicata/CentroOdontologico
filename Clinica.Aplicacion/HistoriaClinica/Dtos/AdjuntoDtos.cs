using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Dominio.HistoriaClinica;

namespace Clinica.Aplicacion.HistoriaClinica.Dtos;

public record AdjuntoDto(
    int Id,
    int EntradaHistoriaClinicaId,
    string NombreOriginal,
    string TipoContenido,
    TipoAdjunto Tipo,
    long TamanoBytes,
    int SubidoPorUsuarioId,
    DateTime FechaCreacion);

/// <summary>Metadatos del archivo que se sube. El contenido viaja aparte, como Stream.</summary>
public record AdjuntarArchivoDto(
    int EntradaId,
    string NombreOriginal,
    string TipoContenido,
    long TamanoBytes);

/// <summary>Archivo listo para descargar. Quien lo recibe tiene que cerrar el Stream.</summary>
public record ArchivoDescargaDto(
    Stream Contenido,
    string NombreOriginal,
    string TipoContenido,
    long TamanoBytes);