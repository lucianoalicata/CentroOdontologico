using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Dominio.Comun;

namespace Clinica.Aplicacion.Turnos.Puertos;

/// <summary>
/// Lectura del historial de turnos combinada con Identidad, Historia clínica y Pagos.
/// Es de solo lectura y nunca devuelve comentarios clínicos.
/// </summary>
public interface IConsultaHistorialTurnos
{
    /// <summary>Busca con los filtros ya validados (rango, permisos y paginación).</summary>
    Task<ResultadoPaginado<TurnoHistorialDto>> BuscarAsync(FiltroHistorialTurnosDto filtro, CancellationToken ct = default);

    Task<TurnoDetalleAdministrativoDto?> ObtenerDetalleAsync(int turnoId, CancellationToken ct = default);
}
