using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Odontograma del paciente que inició sesión (portal), siempre en modo lectura. A diferencia de la
/// consulta del odontólogo, nunca crea un odontograma que todavía no existe. El paciente sale de la
/// sesión: ninguna operación recibe su id.
/// </summary>
public class OdontogramaPacienteService
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;

    public OdontogramaPacienteService(IOdontogramaRepository odontogramas, IUsuarioActual usuario, IReloj reloj)
    {
        _odontogramas = odontogramas;
        _usuario = usuario;
        _reloj = reloj;
    }

    /// <param name="hasta">
    /// Día (en la clínica) para ver el odontograma como quedó al final de esa fecha, por ejemplo
    /// después de una atención. Sin fecha, el estado actual. No puede ser futura.
    /// </param>
    /// <returns>null si la clínica todavía no cargó ese odontograma.</returns>
    public async Task<OdontogramaDto?> ObtenerAsync(
        TipoOdontograma tipo, DateOnly? hasta = null, CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        if (!Enum.IsDefined(tipo))
            throw new DomainException("El tipo de odontograma no es válido.");
        if (hasta > DateOnly.FromDateTime(_reloj.AhoraEnClinica))
            throw new DomainException("La fecha para ver el odontograma no puede ser futura.");

        var inicial = await _odontogramas.ObtenerPorPacienteYTipoAsync(pacienteId, TipoOdontograma.Inicial, ct);
        var odontograma = tipo == TipoOdontograma.Inicial
            ? inicial
            : await _odontogramas.ObtenerPorPacienteYTipoAsync(pacienteId, TipoOdontograma.Evolutivo, ct);
        if (odontograma is null)
            return null;

        var vista = hasta is { } fecha
            ? (fecha, _reloj.AUtc(fecha.AddDays(1).ToDateTime(TimeOnly.MinValue)))
            : ((DateOnly, DateTime)?)null;
        return OdontogramaMapeo.OdontogramaADto(odontograma, inicial, vista);
    }

    /// <summary>Registros de una pieza propia en el inicial y el evolutivo, del más reciente al más antiguo.</summary>
    public async Task<IReadOnlyList<HistorialPiezaItemDto>> HistorialPiezaAsync(
        int codigoFdi, CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        NotacionFdi.Validar(codigoFdi);

        var odontogramas = await _odontogramas.ListarPorPacienteAsync(pacienteId, ct);
        return OdontogramaMapeo.HistorialDePieza(odontogramas, codigoFdi);
    }

    /// <summary>Por cada atención, los registros del odontograma que se hicieron en ella.</summary>
    public async Task<IReadOnlyList<CambiosOdontogramaAtencionDto>> CambiosPorAtencionAsync(
        CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);

        var odontogramas = await _odontogramas.ListarPorPacienteAsync(pacienteId, ct);
        return OdontogramaMapeo.CambiosPorAtencion(odontogramas);
    }
}
