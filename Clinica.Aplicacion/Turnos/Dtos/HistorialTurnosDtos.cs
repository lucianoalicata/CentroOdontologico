using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Dtos;

/// <summary>Cobertura con la que se facturó el turno (o si todavía no se facturó).</summary>
public enum FiltroCobertura
{
    Particular = 1,
    ObraSocial = 2,
    SinFacturar = 3
}

/// <summary>Filtros de la búsqueda de turnos. Las fechas son obligatorias y el rango, acotado.</summary>
public record FiltroHistorialTurnosDto(
    DateOnly Desde,
    DateOnly Hasta,
    int? OdontologoId = null,
    string? Paciente = null,
    EstadoTurno? Estado = null,
    FiltroCobertura? Cobertura = null,
    int? ObraSocialId = null,
    int PageIndex = 1,
    int PageSize = 20);

/// <summary>Turno del historial con los datos de facturación del turno (sin datos clínicos).</summary>
public record TurnoHistorialDto(
    int TurnoId,
    DateOnly Fecha,
    string? HoraInicio,
    string? HoraFin,
    TipoTurno Tipo,
    EstadoTurno Estado,
    int? PacienteId,
    string Paciente,
    string? Dni,
    int OdontologoId,
    string Odontologo,
    string? Motivo,
    bool TieneAtencion,
    bool Facturado,
    /// <summary>"Particular", el nombre de la obra social o null si no se facturó.</summary>
    string? Cobertura,
    decimal MontoPaciente,
    decimal Saldo);

public record PrestacionTurnoDto(string Codigo, string Titulo, int Cantidad, int? PiezaDental);

public record PagoTurnoDto(DateTime Fecha, MedioPago Medio, decimal Monto);

public record CargoTurnoDto(
    int CargoId,
    string Concepto,
    string Cobertura,
    decimal Total,
    decimal MontoObraSocial,
    decimal MontoPaciente,
    decimal Pagado,
    decimal Saldo,
    bool Anulado,
    IReadOnlyList<PagoTurnoDto> Pagos);

/// <summary>
/// Detalle administrativo de un turno: lo que se hizo (prestaciones) y lo que se facturó y cobró.
/// No incluye comentarios clínicos.
/// </summary>
public record TurnoDetalleAdministrativoDto(
    TurnoHistorialDto Turno,
    IReadOnlyList<PrestacionTurnoDto> Prestaciones,
    IReadOnlyList<CargoTurnoDto> Cargos);
