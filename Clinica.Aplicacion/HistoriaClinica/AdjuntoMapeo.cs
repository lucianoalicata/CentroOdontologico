using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Dominio.HistoriaClinica;

namespace Clinica.Aplicacion.HistoriaClinica;

/// <summary>Conversiones compartidas por los casos de uso de adjuntos.</summary>
public static class AdjuntoMapeo
{
    public static AdjuntoDto ADto(ArchivoAdjunto a) => new(
        a.Id,
        a.EntradaHistoriaClinicaId,
        a.NombreOriginal,
        a.TipoContenido,
        a.Tipo,
        a.TamanoBytes,
        a.SubidoPorUsuarioId,
        a.FechaCreacion);
}