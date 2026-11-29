using Clinica.Dominio.ObrasSociales;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.ObrasSociales.Repositorios;

public class AfiliacionRepository : IAfiliacionRepository
{
    private readonly ClinicaDbContext _context;

    public AfiliacionRepository(ClinicaDbContext context) => _context = context;

    public async Task AgregarAsync(Afiliacion afiliacion, CancellationToken ct = default) =>
        await _context.Afiliaciones.AddAsync(afiliacion, ct);

    public Task<Afiliacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        _context.Afiliaciones.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Afiliacion?> ObtenerDelPacienteIncluyendoInactivasAsync(int pacienteId, int obraSocialId, CancellationToken ct = default) =>
        _context.Afiliaciones.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.PacienteId == pacienteId && a.ObraSocialId == obraSocialId, ct);

    public async Task<IReadOnlyList<Afiliacion>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default) =>
        await _context.Afiliaciones.AsNoTracking().Where(a => a.PacienteId == pacienteId).ToListAsync(ct);
}
