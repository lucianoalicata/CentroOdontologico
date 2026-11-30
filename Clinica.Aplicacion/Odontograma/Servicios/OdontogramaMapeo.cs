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
    /// <param name="vistaHistorica">
    /// Fecha (en la clínica) y su límite en UTC cuando se pide el estado de un día pasado: la vista
    /// es de solo lectura.
    /// </param>
    public static OdontogramaDto OdontogramaADto(
        OdontogramaEntidad odontograma,
        OdontogramaEntidad? inicial,
        (DateOnly Fecha, DateTime AntesDeUtc)? vistaHistorica = null)
    {
        var inicialCerrado = odontograma.Tipo == TipoOdontograma.Inicial
            ? odontograma.EstaCerrado
            : inicial?.EstaCerrado == true;
        var motivo = vistaHistorica is { } vista
            ? $"Estado del odontograma al {vista.Fecha:dd/MM/yyyy} (solo lectura)."
            : odontograma.MotivoDeSoloLectura(inicialCerrado);

        return new(
            odontograma.Id,
            odontograma.PacienteId,
            odontograma.Tipo,
            odontograma.EstaCerrado,
            odontograma.FechaCierre,
            odontograma.CerradoPor,
            AdmiteRegistros: motivo is null,
            MotivoSoloLectura: motivo,
            odontograma.EstadoActual(inicial, vistaHistorica?.AntesDeUtc)
                .Select(p => new PiezaOdontogramaDto(
                    p.CodigoFdi,
                    p.Estados
                        .OrderBy(e => e.FechaCreacion)
                        .ThenBy(e => e.Id)
                        .Select(EstadoADto)
                        .ToList()))
                .ToList());
    }
    /// <summary>Registros de una pieza en todos los odontogramas del paciente, del más reciente al más antiguo.</summary>
    public static IReadOnlyList<HistorialPiezaItemDto> HistorialDePieza(
        IEnumerable<OdontogramaEntidad> odontogramas, int codigoFdi) =>
        odontogramas
            .SelectMany(o => o.Piezas
                .Where(p => p.CodigoFdi == codigoFdi)
                .SelectMany(p => p.Estados.Select(e => new HistorialPiezaItemDto(
                    e.Id,
                    o.Tipo,
                    e.CondicionDentalId,
                    e.CondicionCodigo,
                    e.CondicionNombre,
                    e.Superficie,
                    e.Etapa,
                    e.Observaciones,
                    e.EntradaHistoriaClinicaId,
                    e.FechaCreacion))))
            .OrderByDescending(x => x.FechaRegistro)
            .ThenByDescending(x => x.EstadoPiezaId)
            .ToList();

    /// <summary>
    /// Registros asociados a cada entrada de historia clínica (atención), de la más reciente a la más
    /// antigua. Los registros sin entrada no forman parte de ninguna atención y se omiten.
    /// </summary>
    public static IReadOnlyList<CambiosOdontogramaAtencionDto> CambiosPorAtencion(
        IEnumerable<OdontogramaEntidad> odontogramas) =>
        odontogramas
            .SelectMany(o => o.Piezas.SelectMany(p => p.Estados
                .Where(e => e.EntradaHistoriaClinicaId.HasValue)
                .Select(e => (EntradaId: e.EntradaHistoriaClinicaId!.Value, Cambio: new CambioOdontogramaDto(
                    e.Id,
                    o.Tipo,
                    p.CodigoFdi,
                    e.CondicionCodigo,
                    e.CondicionNombre,
                    e.Superficie,
                    e.Etapa,
                    e.Observaciones,
                    e.FechaCreacion)))))
            .GroupBy(x => x.EntradaId)
            .OrderByDescending(g => g.Key)
            .Select(g => new CambiosOdontogramaAtencionDto(
                g.Key,
                g.Select(x => x.Cambio)
                    .OrderBy(c => c.CodigoFdi)
                    .ThenBy(c => c.FechaRegistro)
                    .ThenBy(c => c.EstadoPiezaId)
                    .ToList()))
            .ToList();
}
