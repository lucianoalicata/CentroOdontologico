namespace Clinica.Aplicacion.ObrasSociales.Puertos;

/// <summary>Lectura de datos de Identidad que necesita el módulo de obras sociales.</summary>
public interface IConsultaPacientesObrasSociales
{
    Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default);
}
