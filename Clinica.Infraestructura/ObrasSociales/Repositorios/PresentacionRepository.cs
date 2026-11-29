using Clinica.Dominio.ObrasSociales;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.ObrasSociales.Repositorios;

public class PresentacionRepository : IPresentacionRepository
{
    private readonly ClinicaDbContext _context;

    public PresentacionRepository(ClinicaDbContext context) => _context = context;

    public async Task AgregarAsync(Presentacion presentacion, CancellationToken ct = default) =>
        await _context.Presentaciones.AddAsync(presentacion, ct);

    public Task<Presentacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        _context.Presentaciones.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Presentacion?> ObtenerPorPeriodoAsync(int obraSocialId, int anio, int mes, CancellationToken ct = default) =>
        _context.Presentaciones.Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.ObraSocialId == obraSocialId && p.Anio == anio && p.Mes == mes, ct);

    public async Task<IReadOnlyList<Presentacion>> ListarAsync(int? obraSocialId, CancellationToken ct = default) =>
        await _context.Presentaciones.Include(p => p.Items).AsNoTracking()
            .Where(p => obraSocialId == null || p.ObraSocialId == obraSocialId)
            .OrderByDescending(p => p.Anio).ThenByDescending(p => p.Mes)
            .ToListAsync(ct);
}
