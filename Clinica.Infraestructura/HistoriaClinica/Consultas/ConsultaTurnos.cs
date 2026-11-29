using Clinica.Aplicacion.HistoriaClinica.Puertos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.HistoriaClinica.Consultas;

public class ConsultaTurnos : IConsultaTurnos
{
    private readonly ClinicaDbContext _db;

    public ConsultaTurnos(ClinicaDbContext db)
    {
        _db = db;
    }

    public Task<TurnoAtencionDto?> ObtenerAsync(int turnoId, CancellationToken ct = default) =>
        _db.Turnos
            .AsNoTracking()
            .Where(t => t.Id == turnoId)
            .Select(t => new TurnoAtencionDto(t.OdontologoId, t.PacienteId, t.Estado == EstadoTurno.EnCurso))
            .FirstOrDefaultAsync(ct);
}
