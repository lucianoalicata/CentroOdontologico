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

    /// <param name="inicial">
    /// Odontograma inicial del paciente. Para un evolutivo define si admite registros y aporta
    /// el punto de partida del estado actual; para un inicial se ignora.
    /// </param>
    public static OdontogramaDto OdontogramaADto(OdontogramaEntidad odontograma, OdontogramaEntidad? inicial)
    {
        var inicialCerrado = odontograma.Tipo == TipoOdontograma.Inicial
            ? odontograma.EstaCerrado
            : inicial?.EstaCerrado == true;
        var motivo = odontograma.MotivoDeSoloLectura(inicialCerrado);

        return new(
            odontograma.Id,
            odontograma.PacienteId,
            odontograma.Tipo,
            odontograma.EstaCerrado,
            odontograma.FechaCierre,
            odontograma.CerradoPor,
            AdmiteRegistros: motivo is null,
            MotivoSoloLectura: motivo,
            odontograma.EstadoActual(inicial)
                .Select(p => new PiezaOdontogramaDto(
                    p.CodigoFdi,
                    p.Estados
                        .OrderBy(e => e.FechaCreacion)
                        .ThenBy(e => e.Id)
                        .Select(EstadoADto)
                        .ToList()))
                .ToList());
    }
}
