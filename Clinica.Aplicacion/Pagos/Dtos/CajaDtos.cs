using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos.Dtos;

public record TotalPorMedioDto(MedioPago Medio, int Cantidad, decimal Total);

/// <summary>Caja de un día: cada pago registrado y los totales por medio de pago.</summary>
public record CajaDiaDto(
    DateOnly Fecha,
    IReadOnlyList<MovimientoCajaDto> Movimientos,
    int Cantidad,
    decimal Total,
    IReadOnlyList<TotalPorMedioDto> PorMedio);

/// <summary>Paciente con saldo pendiente; las cuotas vencidas son las impagas con vencimiento anterior a hoy.</summary>
public record SaldoPacienteDto(
    int PacienteId,
    string Paciente,
    string Dni,
    string Telefono,
    decimal Saldo,
    int CargosConSaldo,
    int CuotasVencidas,
    decimal MontoVencido,
    DateOnly? VencimientoMasAntiguo);
