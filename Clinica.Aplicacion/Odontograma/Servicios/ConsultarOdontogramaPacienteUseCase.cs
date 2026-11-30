using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Odontograma del paciente que inició sesión (portal), en modo lectura. A diferencia de la
/// consulta del odontólogo, no crea el odontograma si todavía no existe: devuelve null.
/// </summary>
public class ConsultarOdontogramaPacienteUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IUsuarioActual _usuario;

    public ConsultarOdontogramaPacienteUseCase(IOdontogramaRepository odontogramas, IUsuarioActual usuario)
    {
        _odontogramas = odontogramas;
        _usuario = usuario;
    }

    public async Task<OdontogramaDto?> EjecutarAsync(TipoOdontograma tipo, CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        if (!Enum.IsDefined(tipo))
            throw new DomainException("El tipo de odontograma no es válido.");

        var inicial = await _odontogramas.ObtenerPorPacienteYTipoAsync(pacienteId, TipoOdontograma.Inicial, ct);
        var odontograma = tipo == TipoOdontograma.Inicial
            ? inicial
            : await _odontogramas.ObtenerPorPacienteYTipoAsync(pacienteId, TipoOdontograma.Evolutivo, ct);

        return odontograma is null ? null : OdontogramaMapeo.OdontogramaADto(odontograma, inicial);
    }
}
