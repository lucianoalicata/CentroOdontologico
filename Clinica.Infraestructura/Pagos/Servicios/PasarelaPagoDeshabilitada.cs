using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Comun;

namespace Clinica.Infraestructura.Pagos.Servicios;

/// <summary>
/// Implementación mientras no haya convenio con una pasarela. Para habilitar el pago en línea se
/// registra en su lugar un adaptador (por ejemplo, de Mercado Pago) que cree la preferencia de pago.
/// </summary>
public class PasarelaPagoDeshabilitada : IPasarelaPago
{
    public bool Habilitada => false;

    public Task<IntencionPagoDto> CrearIntencionAsync(SolicitudPagoEnLineaDto solicitud, CancellationToken ct = default) =>
        throw new DomainException("El pago en línea todavía no está disponible. Podés abonar en la clínica.");
}
