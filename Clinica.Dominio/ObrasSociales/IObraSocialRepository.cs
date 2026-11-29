namespace Clinica.Dominio.ObrasSociales;

public interface IObraSocialRepository
{
    Task AgregarAsync(ObraSocial obraSocial, CancellationToken ct = default);
    Task<ObraSocial?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
    Task<ObraSocial?> ObtenerPorIdIncluyendoInactivasAsync(int id, CancellationToken ct = default);
    Task<ObraSocial?> ObtenerPorCodigoIncluyendoInactivasAsync(string codigo, CancellationToken ct = default);

    /// <summary>Ordenadas por nombre. Con <paramref name="incluirInactivas"/> también las dadas de baja.</summary>
    Task<IReadOnlyList<ObraSocial>> ListarAsync(bool incluirInactivas, CancellationToken ct = default);
}
