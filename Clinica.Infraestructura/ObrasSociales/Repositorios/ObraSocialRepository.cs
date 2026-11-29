using Clinica.Dominio.ObrasSociales;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.ObrasSociales.Repositorios;

public class ObraSocialRepository : IObraSocialRepository
{
    private readonly ClinicaDbContext _context;

    public ObraSocialRepository(ClinicaDbContext context) => _context = context;

    public async Task AgregarAsync(ObraSocial obraSocial, CancellationToken ct = default) =>
        await _context.ObrasSociales.AddAsync(obraSocial, ct);

    public Task<ObraSocial?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        _context.ObrasSociales.FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<ObraSocial?> ObtenerPorIdIncluyendoInactivasAsync(int id, CancellationToken ct = default) =>
        _context.ObrasSociales.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<ObraSocial?> ObtenerPorCodigoIncluyendoInactivasAsync(string codigo, CancellationToken ct = default)
    {
        var limpio = codigo.Trim().ToUpperInvariant();
        return _context.ObrasSociales.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Codigo == limpio, ct);
    }

    public async Task<IReadOnlyList<ObraSocial>> ListarAsync(bool incluirInactivas, CancellationToken ct = default)
    {
        var query = _context.ObrasSociales.AsNoTracking();
        if (incluirInactivas)
            query = query.IgnoreQueryFilters();
        return await query.OrderBy(o => o.Nombre).ToListAsync(ct);
    }
}
