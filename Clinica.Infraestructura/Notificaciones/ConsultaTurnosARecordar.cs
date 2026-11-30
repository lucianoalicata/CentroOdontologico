using Clinica.Aplicacion.Notificaciones.Puertos;
using Clinica.Dominio.Notificaciones;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Notificaciones;

public class ConsultaTurnosARecordar : IConsultaTurnosARecordar
{
    private readonly ClinicaDbContext _db;

    public ConsultaTurnosARecordar(ClinicaDbContext db) => _db = db;

    public async Task<IReadOnlyList<TurnoARecordar>> ListarAsync(DateOnly fecha, CancellationToken ct = default)
    {
        var filas = await (
            from turno in _db.Turnos.AsNoTracking()
            where turno.Fecha == fecha && turno.Tipo == TipoTurno.Programado
                  && turno.Estado == EstadoTurno.Pendiente && turno.PacienteId != null
            join paciente in _db.Pacientes.AsNoTracking() on turno.PacienteId equals paciente.Id
            join odontologo in _db.Odontologos.IgnoreQueryFilters().AsNoTracking() on turno.OdontologoId equals odontologo.Id
            join profesional in _db.Usuarios.IgnoreQueryFilters().AsNoTracking() on odontologo.UsuarioId equals profesional.Id
            join cuenta in _db.Usuarios.AsNoTracking() on paciente.UsuarioId equals cuenta.Id into cuentas
            from cuenta in cuentas.DefaultIfEmpty()
            orderby turno.HoraInicio
            select new
            {
                turno.Id,
                PacienteId = paciente.Id,
                Paciente = paciente.Nombre,
                paciente.Telefono,
                Email = cuenta != null ? cuenta.Email : null,
                turno.Fecha,
                turno.HoraInicio,
                Odontologo = profesional.Nombre + " " + profesional.Apellido,
            }).ToListAsync(ct);

        return filas
            .Select(f => new TurnoARecordar(f.Id, f.PacienteId, f.Paciente, f.Telefono, f.Email, f.Fecha,
                f.HoraInicio ?? TimeOnly.MinValue, f.Odontologo))
            .ToList();
    }
}
