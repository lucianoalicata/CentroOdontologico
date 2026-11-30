using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Turnos.Consultas;

public class ConsultaPerfiles : IConsultaPerfiles
{
    private readonly ClinicaDbContext _db;

    public ConsultaPerfiles(ClinicaDbContext db)
    {
        _db = db;
    }

    // El filtro global de borrado lógico deja afuera a los perfiles dados de baja
    public Task<bool> ExisteOdontologoActivoAsync(int odontologoId, CancellationToken ct = default) =>
        _db.Odontologos.AnyAsync(o => o.Id == odontologoId, ct);

    public Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default) =>
        _db.Pacientes.AnyAsync(p => p.Id == pacienteId, ct);

    public Task<PacienteSugeridoDto?> BuscarPacienteActivoPorDniAsync(string dni, CancellationToken ct = default) =>
        _db.Pacientes
            .AsNoTracking()
            .Where(p => p.Dni == dni)
            .Select(p => new PacienteSugeridoDto(p.Id, p.Nombre, p.Apellido, p.Dni))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<int, string>> ObtenerNombresPacientesAsync(
        IEnumerable<int> pacienteIds, CancellationToken ct = default)
    {
        var ids = pacienteIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, string>();

        return await _db.Pacientes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Apellido + ", " + p.Nombre, ct);
    }

    public async Task<IReadOnlyDictionary<int, OdontologoResumenDto>> ObtenerOdontologosAsync(
        IEnumerable<int> odontologoIds, CancellationToken ct = default)
    {
        var ids = odontologoIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, OdontologoResumenDto>();

        return await (
            from odontologo in _db.Odontologos.IgnoreQueryFilters().AsNoTracking()
            join usuario in _db.Usuarios.IgnoreQueryFilters().AsNoTracking() on odontologo.UsuarioId equals usuario.Id
            where ids.Contains(odontologo.Id)
            select new OdontologoResumenDto(odontologo.Id, usuario.Apellido + ", " + usuario.Nombre, odontologo.Especialidad)
        ).ToDictionaryAsync(o => o.Id, ct);
    }
}
