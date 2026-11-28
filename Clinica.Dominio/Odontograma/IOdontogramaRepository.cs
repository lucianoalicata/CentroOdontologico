namespace Clinica.Dominio.Odontograma;

public interface IOdontogramaRepository
{
    Task AgregarAsync(Odontograma odontograma, CancellationToken ct = default);

    Task<Odontograma?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<Odontograma?> ObtenerPorPacienteYTipoAsync(
        int pacienteId,
        TipoOdontograma tipo,
        CancellationToken ct = default);

    Task<IReadOnlyList<Odontograma>> ListarPorPacienteAsync(
        int pacienteId,
        CancellationToken ct = default);

    Task AgregarCondicionAsync(CondicionDental condicion, CancellationToken ct = default);

    Task<CondicionDental?> ObtenerCondicionPorIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<CondicionDental>> ListarCondicionesActivasAsync(CancellationToken ct = default);
}