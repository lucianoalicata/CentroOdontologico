namespace Clinica.Aplicacion.Pagos.Puertos;

/// <summary>Pedido de cobro en línea por el saldo de un cargo.</summary>
public record SolicitudPagoEnLineaDto(int CargoId, int PacienteId, decimal Monto, string Concepto);

/// <summary>Resultado de la pasarela: la página donde el paciente paga y la referencia para conciliar.</summary>
public record IntencionPagoDto(string UrlPago, string Referencia);

/// <summary>
/// Pasarela de pago en línea (Mercado Pago u otra billetera virtual). La confirmación del pago
/// llegará por una notificación de la pasarela que registrará el Pago en el cargo; hoy solo
/// existe el contrato y una implementación que informa que no está habilitada.
/// </summary>
public interface IPasarelaPago
{
    bool Habilitada { get; }

    Task<IntencionPagoDto> CrearIntencionAsync(SolicitudPagoEnLineaDto solicitud, CancellationToken ct = default);
}
