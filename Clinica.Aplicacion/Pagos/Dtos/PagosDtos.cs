using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos.Dtos;

public record GenerarCargoDeAtencionDto(int EntradaId, int? AfiliacionId);

public record CrearCargoManualDto(string Concepto, decimal Importe);

public record FinanciarCargoDto(int Cantidad, DateOnly PrimerVencimiento);

public record RegistrarPagoDto(decimal Monto, MedioPago Medio);

public record AnularCargoDto(string Motivo);

public record CuotaDto(int Numero, decimal Monto, DateOnly Vencimiento, decimal Pagado, decimal Saldo, bool Vencida);

public record PagoDto(int Id, decimal Monto, MedioPago Medio, DateTime Fecha, int RegistradoPor, int? NumeroCuota);

public record CargoDto(
    int Id,
    int PacienteId,
    DateOnly Fecha,
    string Concepto,
    OrigenCargo Origen,
    int? TurnoId,
    int? EntradaHistoriaClinicaId,
    int? PresupuestoId,
    int? ObraSocialId,
    string? ObraSocialNombre,
    string? NumeroAfiliado,
    decimal PorcentajeCobertura,
    decimal Total,
    decimal MontoObraSocial,
    decimal MontoPaciente,
    decimal Pagado,
    decimal Saldo,
    bool EstaSaldado,
    bool Anulado,
    string? MotivoAnulacion,
    IReadOnlyList<LineaPrestacionDto> Items,
    IReadOnlyList<CuotaDto> Cuotas,
    IReadOnlyList<PagoDto> Pagos);

/// <summary>Resumen de la cuenta del paciente: lo facturado a su cargo, lo pagado y lo que debe.</summary>
public record CuentaCorrienteDto(
    int PacienteId,
    decimal TotalFacturado,
    decimal TotalPagado,
    decimal Saldo,
    int CuotasVencidas,
    IReadOnlyList<CargoDto> Cargos);

/// <summary>Atención con prestaciones que todavía no tiene cargo.</summary>
public record AtencionPendienteDto(
    int EntradaId,
    DateOnly Fecha,
    int? TurnoId,
    IReadOnlyList<LineaPrestacionDto> Prestaciones,
    decimal Total);

public record ItemPresupuestoPedidoDto(int PrestacionId, int Cantidad = 1, int? PiezaDental = null);

public record CrearPresupuestoDto(IReadOnlyList<ItemPresupuestoPedidoDto> Items, string? Observaciones);

/// <summary>Cobertura con la que se factura (null: particular) y, si se pide, el plan de cuotas.</summary>
public record AceptarPresupuestoDto(int? AfiliacionId, int? Cuotas, DateOnly? PrimerVencimiento);

public record PresupuestoDto(
    int Id,
    int PacienteId,
    int OdontologoId,
    DateOnly Fecha,
    DateOnly Vencimiento,
    EstadoPresupuesto Estado,
    bool Vencido,
    string? Observaciones,
    decimal Total,
    IReadOnlyList<LineaPrestacionDto> Items);

/// <summary>Cuenta vista por el paciente: sin cargos anulados y con la disponibilidad del pago en línea.</summary>
public record CuentaPacienteDto(CuentaCorrienteDto Cuenta, bool PagoEnLineaDisponible);
