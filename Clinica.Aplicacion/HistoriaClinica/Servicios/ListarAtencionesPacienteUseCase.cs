using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Aplicacion.HistoriaClinica.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Dominio.HistoriaClinica;

namespace Clinica.Aplicacion.HistoriaClinica.Servicios;

/// <summary>
/// Atenciones del paciente que inició sesión (portal), de la más reciente a la más antigua.
/// El paciente es titular de su historia clínica (Ley 26.529): ve las observaciones y las
/// prestaciones, y las entradas corregidas quedan señaladas con la entrada que las corrige.
/// </summary>
public class ListarAtencionesPacienteUseCase
{
    private readonly IHistoriaClinicaRepository _historias;
    private readonly IConsultaProfesionales _profesionales;
    private readonly IUsuarioActual _usuario;

    public ListarAtencionesPacienteUseCase(
        IHistoriaClinicaRepository historias,
        IConsultaProfesionales profesionales,
        IUsuarioActual usuario)
    {
        _historias = historias;
        _profesionales = profesionales;
        _usuario = usuario;
    }

    public async Task<IReadOnlyList<EntradaHistoriaClinicaDto>> EjecutarAsync(CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);

        var historia = await _historias.ObtenerPorPacienteIdAsync(pacienteId, ct);
        if (historia is null)
            return [];

        var entradas = await _historias.ListarEntradasAsync(historia.Id, ct);
        var nombres = await _profesionales.ObtenerNombresOdontologosAsync(entradas.Select(e => e.OdontologoId), ct);
        return HistoriaClinicaMapeo.EntradasADto(entradas, nombres)
            .OrderByDescending(e => e.FechaCreacion)
            .ThenByDescending(e => e.Id)
            .ToList();
    }
}
