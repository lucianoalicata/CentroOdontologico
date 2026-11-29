namespace Clinica.Dominio.ObrasSociales;

public interface IPresentacionRepository
{
    Task AgregarAsync(Presentacion presentacion, CancellationToken ct = default);

    /// <summary>La presentación con sus ítems.</summary>
    Task<Presentacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<Presentacion?> ObtenerPorPeriodoAsync(int obraSocialId, int anio, int mes, CancellationToken ct = default);

    /// <summary>Presentaciones con sus ítems, de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<Presentacion>> ListarAsync(int? obraSocialId, CancellationToken ct = default);
}
