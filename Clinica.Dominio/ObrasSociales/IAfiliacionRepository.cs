namespace Clinica.Dominio.ObrasSociales;

public interface IAfiliacionRepository
{
    Task AgregarAsync(Afiliacion afiliacion, CancellationToken ct = default);
    Task<Afiliacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    /// <summary>Afiliación (activa o dada de baja) del paciente a esa obra social, para reactivarla.</summary>
    Task<Afiliacion?> ObtenerDelPacienteIncluyendoInactivasAsync(int pacienteId, int obraSocialId, CancellationToken ct = default);

    Task<IReadOnlyList<Afiliacion>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default);
}
