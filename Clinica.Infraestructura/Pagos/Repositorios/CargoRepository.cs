using Clinica.Dominio.Pagos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Pagos.Repositorios;

public class CargoRepository : ICargoRepository
{
    private readonly ClinicaDbContext _context;

    public CargoRepository(ClinicaDbContext context) => _context = context;

    private IQueryable<Cargo> ConDetalle() => _context.Cargos
        .Include(c => c.Items)
        .Include(c => c.Cuotas)
        .Include(c => c.Pagos)
        .AsSplitQuery();

    public async Task AgregarAsync(Cargo cargo, CancellationToken ct = default) => await _context.Cargos.AddAsync(cargo, ct);

    public Task<Cargo?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        ConDetalle().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Cargo>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default) =>
        await ConDetalle().AsNoTracking()
            .Where(c => c.PacienteId == pacienteId)
            .OrderByDescending(c => c.Fecha).ThenByDescending(c => c.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Cargo>> ListarConSaldoAsync(CancellationToken ct = default) =>
        await _context.Cargos
            .Include(c => c.Cuotas)
            .Include(c => c.Pagos)
            .AsSplitQuery()
            .AsNoTracking()
            .Where(c => !c.Anulado && c.MontoPaciente > c.Pagos.Sum(p => p.Monto))
            .ToListAsync(ct);

    public Task<bool> ExisteCargoVigenteDeEntradaAsync(int entradaHistoriaClinicaId, CancellationToken ct = default) =>
        _context.Cargos.AnyAsync(c => c.EntradaHistoriaClinicaId == entradaHistoriaClinicaId && !c.Anulado, ct);
}
