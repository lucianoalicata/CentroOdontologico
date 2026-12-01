using Clinica.Dominio.Identidad;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Identidad.Repositorios;

/// <summary>Personal con sus perfiles; ignora el filtro de borrado lógico para poder reactivar.</summary>
public class PersonalRepository : IPersonalRepository
{
    private readonly ClinicaDbContext _db;

    public PersonalRepository(ClinicaDbContext db) => _db = db;

    public Task<Usuario?> ObtenerUsuarioIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default) =>
        _db.Usuarios.IgnoreQueryFilters().Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == usuarioId, ct);

    public Task<OdontologoPerfil?> ObtenerOdontologoIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default) =>
        _db.Odontologos.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.UsuarioId == usuarioId, ct);

    public Task<SecretariaPerfil?> ObtenerSecretariaIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default) =>
        _db.Secretarias.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.UsuarioId == usuarioId, ct);

    public Task<bool> ExisteMatriculaAsync(string matricula, CancellationToken ct = default) =>
        _db.Odontologos.IgnoreQueryFilters().AnyAsync(o => o.Matricula == matricula, ct);

    public Task<bool> ExisteLegajoAsync(string legajo, CancellationToken ct = default) =>
        _db.Secretarias.IgnoreQueryFilters().AnyAsync(s => s.Legajo == legajo, ct);

    public async Task AgregarOdontologoAsync(OdontologoPerfil perfil, CancellationToken ct = default) =>
        await _db.Odontologos.AddAsync(perfil, ct);

    public async Task AgregarSecretariaAsync(SecretariaPerfil perfil, CancellationToken ct = default) =>
        await _db.Secretarias.AddAsync(perfil, ct);
}
