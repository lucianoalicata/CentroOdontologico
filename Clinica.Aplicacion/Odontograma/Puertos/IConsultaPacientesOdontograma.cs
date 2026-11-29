namespace Clinica.Aplicacion.Odontograma.Puertos;

public interface IConsultaPacientesOdontograma
{
    Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default);
}