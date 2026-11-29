namespace Clinica.Aplicacion.Odontograma.Puertos;

/// <summary>
/// Lectura de datos de otros módulos (Identidad e Historia clínica) que necesita el odontograma.
/// Se referencian solo por Id.
/// </summary>
public interface IConsultaPacientesOdontograma
{
    Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default);

    /// <summary>True si la entrada de historia clínica existe y pertenece a la historia de ese paciente.</summary>
    Task<bool> ExisteEntradaDelPacienteAsync(int entradaId, int pacienteId, CancellationToken ct = default);
}