using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Infraestructura.ObrasSociales.Servicios;

/// <summary>
/// Verificación simulada: la clínica no tiene conexión con las obras sociales, así que la
/// respuesta se deduce del número para poder demostrar los tres resultados.
/// - Con menos de 6 o más de 15 dígitos (sin contar separadores): inexistente.
/// - Terminado en 0: suspendido (por ejemplo, por deuda de cuota).
/// - Cualquier otro: activo.
/// </summary>
public class VerificadorAfiliacionSimulado : IVerificadorAfiliacion
{
    public Task<ResultadoVerificacion> VerificarAsync(string codigoObraSocial, string numeroAfiliado, CancellationToken ct = default)
    {
        var digitos = new string(numeroAfiliado.Where(char.IsDigit).ToArray());

        var resultado = digitos.Length is < 6 or > 15
            ? new ResultadoVerificacion(EstadoVerificacion.Inexistente,
                $"{codigoObraSocial} no encontró el afiliado {numeroAfiliado}.")
            : digitos.EndsWith('0')
                ? new ResultadoVerificacion(EstadoVerificacion.Suspendida,
                    $"{codigoObraSocial} informa el afiliado suspendido (verificación simulada).")
                : new ResultadoVerificacion(EstadoVerificacion.Activa,
                    $"{codigoObraSocial} informa el afiliado activo (verificación simulada).");

        return Task.FromResult(resultado);
    }
}
