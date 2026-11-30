using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Identidad.Consultas;

public class ConsultaTurnosPaciente : IConsultaTurnosPaciente
{
    private readonly ClinicaDbContext _db;

    public ConsultaTurnosPaciente(ClinicaDbContext db) => _db = db;

    public Task<int> ContarTurnosPendientesAsync(int pacienteId, DateOnly desde, CancellationToken ct = default) =>
        _db.Turnos
            .AsNoTracking()
            .CountAsync(t => t.PacienteId == pacienteId
                && ((t.Estado == EstadoTurno.Pendiente && t.Fecha >= desde) || t.Estado == EstadoTurno.EnCurso), ct);
}
