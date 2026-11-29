using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales.Puertos;

public record ResultadoVerificacion(EstadoVerificacion Estado, string? Detalle);

/// <summary>
/// Consulta a la obra social si un afiliado está activo. La conexión real con las obras
/// sociales es manual: la implementación actual es simulada y determinística.
/// </summary>
public interface IVerificadorAfiliacion
{
    Task<ResultadoVerificacion> VerificarAsync(string codigoObraSocial, string numeroAfiliado, CancellationToken ct = default);
}
