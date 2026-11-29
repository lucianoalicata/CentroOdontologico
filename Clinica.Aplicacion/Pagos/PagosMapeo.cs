using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos;

public static class PagosMapeo
{
    public static LineaPrestacionDto ADto(LineaPrestacion l) =>
        new(l.Codigo, l.Titulo, l.PrecioUnitario, l.Cantidad, l.PiezaDental);

    public static ItemCargo AItemCargo(LineaPrestacionDto l) =>
        new(l.Codigo, l.Titulo, l.PrecioUnitario, l.Cantidad, l.PiezaDental);

    public static CargoDto ADto(Cargo c, DateOnly hoy, IReadOnlyDictionary<int, string> obrasSociales) => new(
        c.Id, c.PacienteId, c.Fecha, c.Concepto, c.Origen, c.TurnoId, c.EntradaHistoriaClinicaId, c.PresupuestoId,
        c.ObraSocialId,
        c.ObraSocialId is { } os && obrasSociales.TryGetValue(os, out var nombre) ? nombre : null,
        c.NumeroAfiliado, c.PorcentajeCobertura, c.Total, c.MontoObraSocial, c.MontoPaciente,
        c.Pagado, c.Saldo, c.EstaSaldado, c.Anulado, c.MotivoAnulacion,
        c.Items.Select(ADto).ToList(),
        c.EstadoDeCuotas()
            .Select(e => new CuotaDto(e.Cuota.Numero, e.Cuota.Monto, e.Cuota.Vencimiento, e.Pagado, e.Saldo,
                Vencida: !c.Anulado && !e.EstaPaga && e.Cuota.Vencimiento < hoy))
            .ToList(),
        c.Pagos.OrderBy(p => p.Fecha)
            .Select(p => new PagoDto(p.Id, p.Monto, p.Medio, p.Fecha, p.RegistradoPor, p.NumeroCuota))
            .ToList());

    public static PresupuestoDto ADto(Presupuesto p, DateOnly hoy) => new(
        p.Id, p.PacienteId, p.OdontologoId, p.Fecha, p.Vencimiento, p.Estado,
        p.Estado == EstadoPresupuesto.Pendiente && p.EstaVencido(hoy),
        p.Observaciones, p.Total, p.Items.Select(ADto).ToList());
}
