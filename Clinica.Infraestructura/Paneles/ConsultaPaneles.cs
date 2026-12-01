using Clinica.Aplicacion.Paneles.Dtos;
using Clinica.Aplicacion.Paneles.Puertos;
using Clinica.Aplicacion.Turnos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Paneles;

/// <summary>Consultas de lectura de los paneles de inicio (cruzan Turnos, Identidad, Pagos e Historia clínica).</summary>
public class ConsultaPaneles : IConsultaPaneles
{
    private readonly ClinicaDbContext _db;

    public ConsultaPaneles(ClinicaDbContext db) => _db = db;

    public async Task<IReadOnlyList<TurnoPanelDto>> TurnosDelDiaAsync(
        DateOnly fecha, int? odontologoId, CancellationToken ct = default)
    {
        var filas = await (
            from t in _db.Turnos.AsNoTracking()
            where t.Fecha == fecha && (odontologoId == null || t.OdontologoId == odontologoId)
            join p in _db.Pacientes.IgnoreQueryFilters().AsNoTracking() on t.PacienteId equals p.Id into fichas
            from p in fichas.DefaultIfEmpty()
            join o in _db.Odontologos.IgnoreQueryFilters().AsNoTracking() on t.OdontologoId equals o.Id
            join u in _db.Usuarios.IgnoreQueryFilters().AsNoTracking() on o.UsuarioId equals u.Id
            select new
            {
                Turno = t,
                Paciente = p != null ? p.Apellido + ", " + p.Nombre : null,
                Odontologo = u.Apellido + ", " + u.Nombre,
            }).ToListAsync(ct);

        return filas
            .OrderBy(f => f.Turno.HoraInicio.HasValue ? 0 : 1)
            .ThenBy(f => f.Turno.HoraInicio)
            .ThenBy(f => f.Turno.OrdenEntreTurno)
            .Select(f => new TurnoPanelDto(
                f.Turno.Id,
                f.Turno.HoraInicio is { } hora ? TurnoMapeo.AHoraTexto(hora) : null,
                f.Turno.Estado,
                f.Turno.Tipo,
                f.Turno.PacienteId,
                f.Paciente ?? f.Turno.PacienteWalkInNombre ?? "Paciente sin nombre",
                f.Turno.OdontologoId,
                f.Odontologo,
                f.Turno.Motivo,
                f.Turno.HoraLlegada is { } llegada ? TurnoMapeo.AHoraTexto(llegada) : null))
            .ToList();
    }

    public Task<int> ContarPendientesFacturarAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var cargosVigentes = _db.Cargos.AsNoTracking().Where(c => !c.Anulado);
        return _db.Turnos.AsNoTracking()
            .Where(t => t.Fecha >= desde && t.Fecha <= hasta && t.Estado == EstadoTurno.Finalizado)
            .Where(t => !cargosVigentes.Any(c => c.TurnoId == t.Id))
            .CountAsync(ct);
    }

    public async Task<CobrosDelDiaDto> CobrosAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default)
    {
        var porMedio = await (
            from pago in _db.Pagos.AsNoTracking()
            join cargo in _db.Cargos.AsNoTracking() on pago.CargoId equals cargo.Id
            where !cargo.Anulado && pago.Fecha >= desdeUtc && pago.Fecha < hastaUtc
            group pago by pago.Medio into g
            select new CobroPorMedioDto(g.Key, g.Count(), g.Sum(p => p.Monto))
        ).ToListAsync(ct);

        var ordenados = porMedio.OrderBy(m => m.Medio).ToList();
        return new CobrosDelDiaDto(ordenados.Sum(m => m.Cantidad), ordenados.Sum(m => m.Total), ordenados);
    }

    public async Task<IReadOnlyList<PacienteRecienteDto>> PacientesRecientesAsync(
        int odontologoId, DateOnly hasta, int cantidad, CancellationToken ct = default)
    {
        // Primero la última atención por paciente (agrupada en la base) y después los nombres.
        var ultimas = await _db.Turnos.AsNoTracking()
            .Where(t => t.OdontologoId == odontologoId && t.Estado == EstadoTurno.Finalizado
                        && t.PacienteId != null && t.Fecha <= hasta)
            .GroupBy(t => t.PacienteId!.Value)
            .Select(g => new { PacienteId = g.Key, Ultima = g.Max(t => t.Fecha) })
            .OrderByDescending(x => x.Ultima)
            .ThenByDescending(x => x.PacienteId)
            .Take(cantidad)
            .ToListAsync(ct);

        var ids = ultimas.Select(x => x.PacienteId).ToList();
        var nombres = await _db.Pacientes.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Apellido + ", " + p.Nombre, ct);

        // Las fichas dadas de baja no se ofrecen como acceso rápido.
        return ultimas
            .Where(x => nombres.ContainsKey(x.PacienteId))
            .Select(x => new PacienteRecienteDto(x.PacienteId, nombres[x.PacienteId], x.Ultima))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<int, string>> AlertasMedicasAsync(
        IEnumerable<int> pacienteIds, CancellationToken ct = default)
    {
        var ids = pacienteIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, string>();

        return await _db.HistoriasClinicas.AsNoTracking()
            .Where(h => ids.Contains(h.PacienteId) && h.AlertasMedicas != null)
            .ToDictionaryAsync(h => h.PacienteId, h => h.AlertasMedicas!, ct);
    }

    public async Task<IReadOnlyList<TurnosProfesionalMesDto>> TurnosPorProfesionalAsync(
        DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var conteos = await _db.Turnos.AsNoTracking()
            .Where(t => t.Fecha >= desde && t.Fecha <= hasta)
            .GroupBy(t => t.OdontologoId)
            .Select(g => new
            {
                OdontologoId = g.Key,
                Atendidos = g.Count(t => t.Estado == EstadoTurno.Finalizado),
                Ausentes = g.Count(t => t.Estado == EstadoTurno.Ausente),
                Cancelados = g.Count(t => t.Estado == EstadoTurno.Cancelado),
            })
            .ToListAsync(ct);

        var ids = conteos.Select(c => c.OdontologoId).ToList();
        var nombres = await (
            from o in _db.Odontologos.IgnoreQueryFilters().AsNoTracking()
            join u in _db.Usuarios.IgnoreQueryFilters().AsNoTracking() on o.UsuarioId equals u.Id
            where ids.Contains(o.Id)
            select new { o.Id, Nombre = u.Apellido + ", " + u.Nombre }
        ).ToDictionaryAsync(x => x.Id, x => x.Nombre, ct);

        return conteos
            .Select(c => new TurnosProfesionalMesDto(
                c.OdontologoId, nombres.GetValueOrDefault(c.OdontologoId) ?? $"Odontólogo #{c.OdontologoId}",
                c.Atendidos, c.Ausentes, c.Cancelados, 0m))
            .ToList();
    }

    public async Task<FacturacionMesDto> FacturadoAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var cargos = _db.Cargos.AsNoTracking().Where(c => !c.Anulado && c.Fecha >= desde && c.Fecha <= hasta);
        return new FacturacionMesDto(
            await cargos.SumAsync(c => c.Total, ct),
            await cargos.SumAsync(c => c.MontoObraSocial, ct),
            await cargos.SumAsync(c => c.MontoPaciente, ct));
    }
}
