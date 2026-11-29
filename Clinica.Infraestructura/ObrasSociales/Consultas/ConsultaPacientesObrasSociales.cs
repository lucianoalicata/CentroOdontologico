using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.ObrasSociales.Consultas;

public class ConsultaPacientesObrasSociales : IConsultaPacientesObrasSociales
{
    private readonly ClinicaDbContext _context;

    public ConsultaPacientesObrasSociales(ClinicaDbContext context) => _context = context;

    // El filtro global de borrado lógico deja afuera a los pacientes dados de baja.
    public Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default) =>
        _context.Pacientes.AnyAsync(p => p.Id == pacienteId, ct);
}
