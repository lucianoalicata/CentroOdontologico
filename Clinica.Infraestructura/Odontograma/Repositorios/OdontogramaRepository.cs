using Clinica.Dominio.Odontograma;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;

namespace Clinica.Infraestructura.Odontograma.Repositorios;

public class OdontogramaRepository : IOdontogramaRepository
{
    private readonly ClinicaDbContext _context;

    public OdontogramaRepository(ClinicaDbContext context)
    {
        _context = context;
    }

    public async Task AgregarAsync(OdontogramaEntidad odontograma, CancellationToken ct = default)
    {
        await _context.Odontogramas.AddAsync(odontograma, ct);
    }

    public async Task<OdontogramaEntidad?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Odontogramas
            .Include(o => o.Piezas)
                .ThenInclude(p => p.Estados)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<OdontogramaEntidad?> ObtenerPorPacienteYTipoAsync(
        int pacienteId,
        TipoOdontograma tipo,
        CancellationToken ct = default)
    {
        return await _context.Odontogramas
            .Include(o => o.Piezas)
                .ThenInclude(p => p.Estados)
            .FirstOrDefaultAsync(o => o.PacienteId == pacienteId && o.Tipo == tipo, ct);
    }

    public async Task<IReadOnlyList<OdontogramaEntidad>> ListarPorPacienteAsync(
        int pacienteId,
        CancellationToken ct = default)
    {
        return await _context.Odontogramas
            .AsNoTracking()
            .Include(o => o.Piezas)
                .ThenInclude(p => p.Estados)
            .Where(o => o.PacienteId == pacienteId)
            .OrderBy(o => o.Tipo)
            .ThenByDescending(o => o.FechaCreacion)
            .ToListAsync(ct);
    }

    public async Task AgregarCondicionAsync(CondicionDental condicion, CancellationToken ct = default)
    {
        await _context.CondicionesDentales.AddAsync(condicion, ct);
    }

    public async Task<CondicionDental?> ObtenerCondicionPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.CondicionesDentales.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<CondicionDental>> ListarCondicionesActivasAsync(CancellationToken ct = default)
    {
        return await _context.CondicionesDentales
            .AsNoTracking()
            .Where(c => c.Activa)
            .OrderBy(c => c.Nombre)
            .ToListAsync(ct);
    }
}