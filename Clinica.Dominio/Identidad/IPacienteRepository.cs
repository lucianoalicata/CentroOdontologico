using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Identidad;

public interface IPacienteRepository
{
    Task AgregarAsync(PacientePerfil paciente, CancellationToken ct = default);
    Task<PacientePerfil?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
    Task<PacientePerfil?> ObtenerPorDniIncluyendoInactivosAsync(string dni, CancellationToken ct = default);
    Task<PacientePerfil?> ObtenerPorIdIncluyendoInactivosAsync(int id, CancellationToken ct = default);
    /// <param name="inactivos">True para buscar entre los pacientes dados de baja (para reactivarlos).</param>
    Task<ResultadoPaginado<PacientePerfil>> BuscarPaginadoAsync(
        string? filtro,
        bool inactivos,
        int pageIndex,
        int pageSize,
        CancellationToken ct = default);
}