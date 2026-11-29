using Clinica.Dominio.Pagos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Pagos.Repositorios;

public class PresupuestoRepository : IPresupuestoRepository
{
    private readonly ClinicaDbContext _context;

    public PresupuestoRepository(ClinicaDbContext context) => _context = context;

    public async Task AgregarAsync(Presupuesto presupuesto, CancellationToken ct = default) =>
        await _context.Presupuestos.AddAsync(presupuesto, ct);

    public Task<Presupuesto?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        _context.Presupuestos.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Presupuesto>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default) =>
        await _context.Presupuestos.Include(p => p.Items).AsNoTracking()
            .Where(p => p.PacienteId == pacienteId)
            .OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id)
            .ToListAsync(ct);
}
