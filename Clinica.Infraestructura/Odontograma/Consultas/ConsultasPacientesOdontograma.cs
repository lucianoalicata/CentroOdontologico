using Clinica.Aplicacion.Odontograma.Puertos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Odontograma.Consultas;

public class ConsultaPacientesOdontograma : IConsultaPacientesOdontograma
{
    private readonly ClinicaDbContext _context;

    public ConsultaPacientesOdontograma(ClinicaDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default)
    {
        return await _context.Pacientes
            .AsNoTracking()
            .AnyAsync(p => p.Id == pacienteId, ct);
    }

    public Task<bool> ExisteEntradaDelPacienteAsync(int entradaId, int pacienteId, CancellationToken ct = default) =>
        _context.EntradasHistoriaClinica
            .AsNoTracking()
            .AnyAsync(e => e.Id == entradaId
                && _context.HistoriasClinicas.Any(h => h.Id == e.HistoriaClinicaId && h.PacienteId == pacienteId), ct);
}
