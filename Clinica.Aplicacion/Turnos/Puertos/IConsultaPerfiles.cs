using Clinica.Aplicacion.Turnos.Dtos;

namespace Clinica.Aplicacion.Turnos.Puertos;

/// <summary>
/// Lectura de datos de Identidad que necesita el módulo de Turnos.
/// Turnos referencia a pacientes y odontólogos solo por Id.
/// </summary>
public interface IConsultaPerfiles
{
    Task<bool> ExisteOdontologoActivoAsync(int odontologoId, CancellationToken ct = default);
    Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default);

    /// <summary>Paciente activo con ese DNI (sin puntos ni espacios), o null si no hay ficha.</summary>
    Task<PacienteSugeridoDto?> BuscarPacienteActivoPorDniAsync(string dni, CancellationToken ct = default);

    /// <summary>
    /// Nombre para mostrar ("Apellido, Nombre") de cada paciente, incluidos los dados de baja,
    /// para que la agenda siga mostrando turnos viejos.
    /// </summary>
    Task<IReadOnlyDictionary<int, string>> ObtenerNombresPacientesAsync(IEnumerable<int> pacienteIds, CancellationToken ct = default);

    /// <summary>Nombre ("Apellido, Nombre") y especialidad de cada odontólogo, incluidos los dados de baja.</summary>
    Task<IReadOnlyDictionary<int, OdontologoResumenDto>> ObtenerOdontologosAsync(
        IEnumerable<int> odontologoIds, CancellationToken ct = default);
}
