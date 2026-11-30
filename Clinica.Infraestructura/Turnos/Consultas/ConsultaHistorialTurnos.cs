using Clinica.Aplicacion.Turnos;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Turnos.Consultas;

/// <summary>
/// Historial de turnos: filtra en la base y completa cada página con el profesional, si la
/// atención se registró y la facturación del turno. Nunca lee comentarios clínicos.
/// </summary>
public class ConsultaHistorialTurnos : IConsultaHistorialTurnos
{
    private const string Particular = "Particular";
    private readonly ClinicaDbContext _db;

    public ConsultaHistorialTurnos(ClinicaDbContext db) => _db = db;

    private sealed record Fila(Turno Turno, string? Nombre, string? Apellido, string? Dni);

    public async Task<ResultadoPaginado<TurnoHistorialDto>> BuscarAsync(
        FiltroHistorialTurnosDto filtro, CancellationToken ct = default)
    {
        var query =
            from t in _db.Turnos.AsNoTracking()
            where t.Fecha >= filtro.Desde && t.Fecha <= filtro.Hasta
            join p in _db.Pacientes.IgnoreQueryFilters().AsNoTracking() on t.PacienteId equals p.Id into fichas
            from p in fichas.DefaultIfEmpty()
            select new { t, p };

        if (filtro.OdontologoId is { } odontologoId)
            query = query.Where(x => x.t.OdontologoId == odontologoId);

        if (filtro.Estado is { } estado)
            query = query.Where(x => x.t.Estado == estado);

        // Paciente: palabras en el nombre de la ficha o en el provisorio; números en el DNI.
        var criterio = CriterioBusquedaPaciente.Crear(filtro.Paciente);
        foreach (var palabra in criterio.Palabras)
            query = query.Where(x =>
                (x.p != null && (x.p.Nombre.Contains(palabra) || x.p.Apellido.Contains(palabra)))
                || (x.p == null && x.t.PacienteWalkInNombre != null && x.t.PacienteWalkInNombre.Contains(palabra)));
        if (criterio.Digitos is { } digitos)
            query = query.Where(x =>
                (x.p != null && x.p.Dni.Contains(digitos))
                || (x.t.PacienteWalkInDni != null && x.t.PacienteWalkInDni.Contains(digitos)));

        var cargosVigentes = _db.Cargos.AsNoTracking().Where(c => !c.Anulado);
        query = filtro.Cobertura switch
        {
            FiltroCobertura.SinFacturar => query.Where(x => !cargosVigentes.Any(c => c.TurnoId == x.t.Id)),
            FiltroCobertura.Particular => query.Where(x => cargosVigentes.Any(c => c.TurnoId == x.t.Id && c.ObraSocialId == null)),
            FiltroCobertura.ObraSocial => query.Where(x => cargosVigentes.Any(c =>
                c.TurnoId == x.t.Id && c.ObraSocialId != null
                && (filtro.ObraSocialId == null || c.ObraSocialId == filtro.ObraSocialId))),
            _ => query,
        };

        var total = await query.CountAsync(ct);
        var pagina = await query
            .OrderByDescending(x => x.t.Fecha)
            .ThenByDescending(x => x.t.HoraInicio)
            .ThenByDescending(x => x.t.Id)
            .Skip((filtro.PageIndex - 1) * filtro.PageSize)
            .Take(filtro.PageSize)
            .Select(x => new Fila(x.t, x.p != null ? x.p.Nombre : null, x.p != null ? x.p.Apellido : null, x.p != null ? x.p.Dni : null))
            .ToListAsync(ct);

        var items = await CompletarAsync(pagina, ct);
        return new ResultadoPaginado<TurnoHistorialDto>(items, total, filtro.PageIndex, filtro.PageSize);
    }

    public async Task<TurnoDetalleAdministrativoDto?> ObtenerDetalleAsync(int turnoId, CancellationToken ct = default)
    {
        var fila = await (
            from t in _db.Turnos.AsNoTracking()
            where t.Id == turnoId
            join p in _db.Pacientes.IgnoreQueryFilters().AsNoTracking() on t.PacienteId equals p.Id into fichas
            from p in fichas.DefaultIfEmpty()
            select new Fila(t, p != null ? p.Nombre : null, p != null ? p.Apellido : null, p != null ? p.Dni : null)
        ).FirstOrDefaultAsync(ct);
        if (fila is null)
            return null;

        var turno = (await CompletarAsync([fila], ct))[0];

        // Solo datos estructurados de las prestaciones: los comentarios clínicos no se leen.
        var prestaciones = await (
            from e in _db.EntradasHistoriaClinica.AsNoTracking()
            where e.TurnoId == turnoId
            join pr in _db.PrestacionesRealizadas.AsNoTracking() on e.Id equals pr.EntradaHistoriaClinicaId
            orderby e.Id, pr.Id
            select new PrestacionTurnoDto(pr.Codigo, pr.Titulo, pr.Cantidad, pr.PiezaDental)
        ).ToListAsync(ct);

        var cargos = await _db.Cargos.AsNoTracking()
            .Include(c => c.Pagos)
            .Where(c => c.TurnoId == turnoId)
            .OrderBy(c => c.Id)
            .ToListAsync(ct);
        var obras = await NombresObrasSocialesAsync(cargos, ct);

        var cargosDto = cargos.Select(c => new CargoTurnoDto(
            c.Id, c.Concepto, NombreCobertura(c, obras), c.Total, c.MontoObraSocial, c.MontoPaciente,
            c.Pagado, c.Saldo, c.Anulado,
            c.Pagos.OrderBy(p => p.Fecha).Select(p => new PagoTurnoDto(p.Fecha, p.Medio, p.Monto)).ToList()))
            .ToList();

        return new TurnoDetalleAdministrativoDto(turno, prestaciones, cargosDto);
    }

    private async Task<IReadOnlyList<TurnoHistorialDto>> CompletarAsync(IReadOnlyList<Fila> filas, CancellationToken ct)
    {
        if (filas.Count == 0)
            return [];

        var ids = filas.Select(f => f.Turno.Id).ToList();
        var odontologoIds = filas.Select(f => f.Turno.OdontologoId).Distinct().ToList();

        var odontologos = await (
            from o in _db.Odontologos.IgnoreQueryFilters().AsNoTracking()
            join u in _db.Usuarios.IgnoreQueryFilters().AsNoTracking() on o.UsuarioId equals u.Id
            where odontologoIds.Contains(o.Id)
            select new { o.Id, Nombre = u.Apellido + ", " + u.Nombre }
        ).ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);

        var conAtencion = (await _db.EntradasHistoriaClinica.AsNoTracking()
            .Where(e => e.TurnoId != null && ids.Contains(e.TurnoId.Value))
            .Select(e => e.TurnoId!.Value)
            .Distinct()
            .ToListAsync(ct)).ToHashSet();

        var cargos = await _db.Cargos.AsNoTracking()
            .Include(c => c.Pagos)
            .Where(c => c.TurnoId != null && ids.Contains(c.TurnoId.Value) && !c.Anulado)
            .ToListAsync(ct);
        var obras = await NombresObrasSocialesAsync(cargos, ct);
        var cargosPorTurno = cargos.ToLookup(c => c.TurnoId!.Value);

        return filas.Select(f =>
        {
            var t = f.Turno;
            var delTurno = cargosPorTurno[t.Id].ToList();
            var paciente = f.Apellido is not null
                ? $"{f.Apellido}, {f.Nombre}"
                : t.PacienteWalkInNombre ?? "Sin datos";
            var coberturas = delTurno.Select(c => NombreCobertura(c, obras)).Distinct().ToList();

            return new TurnoHistorialDto(
                t.Id, t.Fecha,
                t.HoraInicio is { } hi ? TurnoMapeo.AHoraTexto(hi) : null,
                t.HoraFin is { } hf ? TurnoMapeo.AHoraTexto(hf) : null,
                t.Tipo, t.Estado, t.PacienteId, paciente, f.Dni ?? t.PacienteWalkInDni,
                t.OdontologoId, odontologos.GetValueOrDefault(t.OdontologoId) ?? $"Odontólogo #{t.OdontologoId}",
                t.Motivo,
                TieneAtencion: conAtencion.Contains(t.Id),
                Facturado: delTurno.Count > 0,
                Cobertura: coberturas.Count == 0 ? null : string.Join(" y ", coberturas),
                MontoPaciente: delTurno.Sum(c => c.MontoPaciente),
                Saldo: delTurno.Sum(c => c.Saldo));
        }).ToList();
    }

    private async Task<Dictionary<int, string>> NombresObrasSocialesAsync(IEnumerable<Cargo> cargos, CancellationToken ct)
    {
        var ids = cargos.Where(c => c.ObraSocialId != null).Select(c => c.ObraSocialId!.Value).Distinct().ToList();
        if (ids.Count == 0)
            return [];
        return await _db.ObrasSociales.IgnoreQueryFilters().AsNoTracking()
            .Where(o => ids.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);
    }

    private static string NombreCobertura(Cargo cargo, IReadOnlyDictionary<int, string> obras) =>
        cargo.ObraSocialId is { } id ? obras.GetValueOrDefault(id) ?? $"Obra social #{id}" : Particular;
}
