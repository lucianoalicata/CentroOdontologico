using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.ObrasSociales;
using Clinica.Infraestructura.Comun;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Pagos.Consultas;

/// <summary>Lee las entradas de historia clínica con sus prestaciones (sin el comentario clínico).</summary>
public class ConsultaAtenciones : IConsultaAtenciones
{
    private readonly ClinicaDbContext _context;

    public ConsultaAtenciones(ClinicaDbContext context) => _context = context;

    public async Task<AtencionCobrableDto?> ObtenerAsync(int entradaId, CancellationToken ct = default) =>
        (await Consultar(e => e.Id == entradaId, ct)).FirstOrDefault();

    public async Task<IReadOnlyList<AtencionCobrableDto>> ListarConPrestacionesAsync(int pacienteId, CancellationToken ct = default) =>
        (await Consultar(null, ct, pacienteId)).Where(a => a.Prestaciones.Count > 0).ToList();

    private async Task<List<AtencionCobrableDto>> Consultar(
        System.Linq.Expressions.Expression<Func<Dominio.HistoriaClinica.EntradaHistoriaClinica, bool>>? filtro,
        CancellationToken ct,
        int? pacienteId = null)
    {
        var entradas = _context.EntradasHistoriaClinica.AsNoTracking();
        if (filtro is not null)
            entradas = entradas.Where(filtro);

        // Proyección explícita: solo los datos para facturar, sin el comentario clínico.
        var filas = await entradas
            .Join(_context.HistoriasClinicas, e => e.HistoriaClinicaId, h => h.Id, (e, h) => new { Entrada = e, h.PacienteId })
            .Where(x => pacienteId == null || x.PacienteId == pacienteId)
            .OrderByDescending(x => x.Entrada.FechaCreacion)
            .Select(x => new
            {
                x.Entrada.Id,
                x.PacienteId,
                x.Entrada.TurnoId,
                x.Entrada.FechaCreacion,
                Prestaciones = x.Entrada.Prestaciones
                    .Select(p => new LineaPrestacionDto(p.Codigo, p.Titulo, p.PrecioUnitario, p.Cantidad, p.PiezaDental))
                    .ToList(),
            })
            .ToListAsync(ct);

        return filas
            .Select(x => new AtencionCobrableDto(
                x.Id, x.PacienteId, x.TurnoId, RelojClinica.FechaEnClinica(x.FechaCreacion), x.Prestaciones))
            .ToList();
    }
}

public class ConsultaCoberturas : IConsultaCoberturas
{
    private readonly ClinicaDbContext _context;

    public ConsultaCoberturas(ClinicaDbContext context) => _context = context;

    public Task<CoberturaDisponibleDto?> ObtenerAsync(int afiliacionId, CancellationToken ct = default) =>
        _context.Afiliaciones.AsNoTracking()
            .Where(a => a.Id == afiliacionId)
            .Join(_context.ObrasSociales.IgnoreQueryFilters(), a => a.ObraSocialId, o => o.Id, (a, o) => new CoberturaDisponibleDto(
                a.Id, a.PacienteId, o.Id, o.Nombre, a.NumeroAfiliado, o.PorcentajeCobertura,
                // Se factura solo con afiliación verificada y obra social vigente.
                a.EstadoVerificacion == EstadoVerificacion.Activa && o.Activo))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<int, string>> ObtenerNombresObrasSocialesAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var lista = ids.ToList();
        return await _context.ObrasSociales.IgnoreQueryFilters().AsNoTracking()
            .Where(o => lista.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);
    }
}

public class ConsultaCatalogoPrestaciones : IConsultaCatalogoPrestaciones
{
    private readonly ClinicaDbContext _context;

    public ConsultaCatalogoPrestaciones(ClinicaDbContext context) => _context = context;

    public Task<PrestacionCotizableDto?> ObtenerActivaAsync(int prestacionId, CancellationToken ct = default) =>
        _context.Prestaciones.AsNoTracking()
            .Where(p => p.Id == prestacionId)
            .Select(p => new PrestacionCotizableDto(p.Id, p.Codigo, p.Titulo, p.PrecioParticular))
            .FirstOrDefaultAsync(ct);
}

public class ConsultaPacientesPagos : IConsultaPacientesPagos
{
    private readonly ClinicaDbContext _context;

    public ConsultaPacientesPagos(ClinicaDbContext context) => _context = context;

    public Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default) =>
        _context.Pacientes.AnyAsync(p => p.Id == pacienteId, ct);
}

public class ConsultaPresentaciones : IConsultaPresentaciones
{
    private readonly ClinicaDbContext _context;

    public ConsultaPresentaciones(ClinicaDbContext context) => _context = context;

    public Task<bool> CargoFuePresentadoAsync(int cargoId, CancellationToken ct = default) =>
        _context.ItemsPresentacion.AnyAsync(i => i.CargoId == cargoId, ct);
}

/// <summary>Caja del día y contactos de pacientes con saldo (cruza Pagos e Identidad).</summary>
public class ConsultaCaja : IConsultaCaja
{
    private readonly ClinicaDbContext _context;

    public ConsultaCaja(ClinicaDbContext context) => _context = context;

    public async Task<IReadOnlyList<MovimientoCajaDto>> ListarPagosAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default) =>
        await (
            from pago in _context.Pagos.AsNoTracking()
            where pago.Fecha >= desdeUtc && pago.Fecha < hastaUtc
            join cargo in _context.Cargos.AsNoTracking() on pago.CargoId equals cargo.Id
            join paciente in _context.Pacientes.IgnoreQueryFilters().AsNoTracking() on cargo.PacienteId equals paciente.Id
            join usuario in _context.Usuarios.IgnoreQueryFilters().AsNoTracking() on pago.RegistradoPor equals usuario.Id into usuarios
            from usuario in usuarios.DefaultIfEmpty()
            orderby pago.Fecha, pago.Id
            select new MovimientoCajaDto(
                pago.Id,
                pago.Fecha,
                pago.Medio,
                pago.Monto,
                pago.NumeroCuota,
                cargo.Id,
                cargo.Concepto,
                paciente.Id,
                paciente.Apellido + ", " + paciente.Nombre,
                usuario != null ? usuario.Apellido + ", " + usuario.Nombre : "Usuario #" + pago.RegistradoPor)
        ).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, ContactoPacienteDto>> ObtenerContactosAsync(
        IEnumerable<int> pacienteIds, CancellationToken ct = default)
    {
        var ids = pacienteIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, ContactoPacienteDto>();

        return await _context.Pacientes.IgnoreQueryFilters().AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new ContactoPacienteDto(p.Id, p.Apellido + ", " + p.Nombre, p.Dni, p.Telefono))
            .ToDictionaryAsync(p => p.PacienteId, ct);
    }
}
