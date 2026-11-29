using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Dominio.Odontograma;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

internal static class OdontogramaMapeo
{
    public static EstadoPiezaDto EstadoADto(EstadoPieza estado) =>
        new(
            estado.Id,
            estado.CondicionDentalId,
            estado.CondicionCodigo,
            estado.CondicionNombre,
            estado.Superficie,
            estado.Etapa,
            estado.Observaciones,
            estado.EntradaHistoriaClinicaId,
            estado.FechaCreacion);

    public static PiezaOdontogramaDto PiezaADto(PiezaOdontograma pieza) =>
        new(
            pieza.Id,
            pieza.CodigoFdi,
            pieza.Estados
                .OrderBy(e => e.FechaCreacion)
                .ThenBy(e => e.Id)
                .Select(EstadoADto)
                .ToList());

    public static OdontogramaDto OdontogramaADto(OdontogramaEntidad odontograma) =>
        new(
            odontograma.Id,
            odontograma.PacienteId,
            odontograma.Tipo,
            odontograma.EstaCerrado,
            odontograma.FechaCierre,
            odontograma.CerradoPor,
            odontograma.Piezas
                .OrderBy(p => p.CodigoFdi)
                .Select(PiezaADto)
                .ToList());
}