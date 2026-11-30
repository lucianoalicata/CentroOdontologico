using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Obtiene el odontograma del paciente (Inicial o Evolutivo); si aún no existe, lo crea y persiste.
/// </summary>
public class ObtenerOdontogramaUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IConsultaPacientesOdontograma _pacientes;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReloj _reloj;

    public ObtenerOdontogramaUseCase(
        IOdontogramaRepository odontogramas,
        IConsultaPacientesOdontograma pacientes,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork,
        IReloj reloj)
    {
        _odontogramas = odontogramas;
        _pacientes = pacientes;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
        _reloj = reloj;
    }

    /// <param name="hasta">
    /// Fecha (en la clínica) para ver el odontograma como quedó al final de ese día, por ejemplo
    /// después de una atención anterior. Sin fecha, el estado actual.
    /// </param>
    public async Task<OdontogramaDto> EjecutarAsync(
        int pacienteId,
        TipoOdontograma tipo,
        CancellationToken ct = default,
        DateOnly? hasta = null)
    {
        PermisosOdontograma.ExigirConsulta(_usuario);
        Guard.IdValido(pacienteId, "Paciente");

        if (!Enum.IsDefined(tipo))
            throw new DomainException("El tipo de odontograma no es válido.");

        if (!await _pacientes.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");

        var odontograma = await _odontogramas.ObtenerPorPacienteYTipoAsync(pacienteId, tipo, ct);
        if (odontograma is null)
        {
            odontograma = tipo == TipoOdontograma.Inicial
                ? OdontogramaEntidad.CrearInicial(pacienteId)
                : OdontogramaEntidad.CrearEvolutivo(pacienteId);

            await _odontogramas.AgregarAsync(odontograma, ct);
            await _unitOfWork.GuardarCambiosAsync(ct);
        }

        var inicial = tipo == TipoOdontograma.Inicial
            ? odontograma
            : await _odontogramas.ObtenerPorPacienteYTipoAsync(pacienteId, TipoOdontograma.Inicial, ct);

        var vista = hasta is { } fecha
            ? (fecha, _reloj.AUtc(fecha.AddDays(1).ToDateTime(TimeOnly.MinValue)))
            : ((DateOnly, DateTime)?)null;
        return OdontogramaMapeo.OdontogramaADto(odontograma, inicial, vista);
    }
}