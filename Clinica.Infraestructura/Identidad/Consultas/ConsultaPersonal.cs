using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Identidad.Consultas;

/// <summary>Lecturas del personal (usuarios que no son solo pacientes) con sus perfiles.</summary>
public class ConsultaPersonal : IConsultaPersonal
{
    private readonly ClinicaDbContext _db;

    public ConsultaPersonal(ClinicaDbContext db) => _db = db;

    public async Task<IReadOnlyList<PersonalDto>> ListarAsync(bool inactivos, CancellationToken ct = default) =>
        (await ConsultarAsync(u => u.Activo != inactivos, ct))
            .OrderBy(p => p.Apellido).ThenBy(p => p.Nombre)
            .ToList();

    public async Task<PersonalDto?> ObtenerAsync(int usuarioId, CancellationToken ct = default) =>
        (await ConsultarAsync(u => u.Id == usuarioId, ct)).FirstOrDefault();

    public Task<int> ContarTurnosPendientesAsync(int odontologoId, DateOnly desde, CancellationToken ct = default) =>
        _db.Turnos.AsNoTracking()
            .CountAsync(t => t.OdontologoId == odontologoId && t.Estado == EstadoTurno.Pendiente && t.Fecha >= desde, ct);

    private async Task<List<PersonalDto>> ConsultarAsync(
        System.Linq.Expressions.Expression<Func<Usuario, bool>> filtro, CancellationToken ct)
    {
        var usuarios = await _db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Include(u => u.Roles)
            .Where(filtro)
            .Where(u => u.Roles.Any(r =>
                r.Rol == RolUsuario.Odontologo || r.Rol == RolUsuario.Secretaria || r.Rol == RolUsuario.Administrador))
            .ToListAsync(ct);

        var ids = usuarios.Select(u => u.Id).ToList();
        var odontologos = await _db.Odontologos.IgnoreQueryFilters().AsNoTracking()
            .Where(o => ids.Contains(o.UsuarioId)).ToDictionaryAsync(o => o.UsuarioId, ct);
        var secretarias = await _db.Secretarias.IgnoreQueryFilters().AsNoTracking()
            .Where(s => ids.Contains(s.UsuarioId)).ToDictionaryAsync(s => s.UsuarioId, ct);

        return usuarios.Select(u =>
        {
            var od = odontologos.GetValueOrDefault(u.Id);
            var sec = secretarias.GetValueOrDefault(u.Id);
            return new PersonalDto(
                u.Id, u.Nombre, u.Apellido, u.Email,
                u.Roles.Select(r => r.Rol).Where(r => r != RolUsuario.Paciente).OrderBy(r => r).ToList(),
                od?.Id, od?.Matricula, od?.Especialidad,
                sec?.Id, sec?.Legajo,
                u.Activo, u.FechaBaja);
        }).ToList();
    }
}
