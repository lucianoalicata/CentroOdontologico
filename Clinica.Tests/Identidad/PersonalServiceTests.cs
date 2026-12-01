using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Identidad;

public class PersonalServiceTests
{
    private const int AdminId = 60;
    private readonly FakePersonal _datos = new();

    private PersonalService Crear(FakeUsuarioActual? usuario = null) =>
        new(_datos, _datos, _datos, new FakeHasherPersonal(), usuario ?? FakeUsuarioActual.Administrador(AdminId),
            new FakeTransaccionesPersonal(), _datos, new FakeReloj(new DateTime(2026, 11, 30, 10, 0, 0)));

    private static AltaOdontologoDto Odontologo(string email = "nuevo@clinica.test", string matricula = "MP-1234") =>
        new("Laura", "Gómez", email, "clave2026", matricula, "Ortodoncia");

    [Fact]
    public async Task AltaOdontologo_CuandoLosDatosSonValidos_EntoncesCreaUsuarioYPerfil()
    {
        var alta = await Crear().AltaOdontologoAsync(Odontologo());

        Assert.Equal("nuevo@clinica.test", alta.Email);
        Assert.Equal("MP-1234", alta.Matricula);
        Assert.Contains(RolUsuario.Odontologo, alta.Roles);
        Assert.Equal("hash:clave2026", Assert.Single(_datos.Usuarios).PasswordHash);
    }

    [Fact]
    public async Task AltaOdontologo_CuandoLaMatriculaOElEmailYaExisten_EntoncesLanzaDomainExceptionSinGuardar()
    {
        await Crear().AltaOdontologoAsync(Odontologo());

        await Assert.ThrowsAsync<DomainException>(() => Crear().AltaOdontologoAsync(Odontologo("otro@clinica.test")));
        await Assert.ThrowsAsync<DomainException>(() => Crear().AltaOdontologoAsync(Odontologo(matricula: "MP-9")));
        Assert.Single(_datos.Usuarios);
    }

    [Fact]
    public async Task AltaSecretaria_CuandoLaContrasenaEsDebil_EntoncesLanzaDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Crear().AltaSecretariaAsync(new AltaSecretariaDto("Ana", "Ruiz", "ana@clinica.test", "corta", "L-1")));
        Assert.Empty(_datos.Usuarios);
    }

    [Fact]
    public async Task DarDeBaja_CuandoElOdontologoTieneTurnosPendientes_EntoncesLoRechaza()
    {
        var alta = await Crear().AltaOdontologoAsync(Odontologo());
        _datos.TurnosPendientes = 2;

        var ex = await Assert.ThrowsAsync<DomainException>(() => Crear().DarDeBajaAsync(alta.UsuarioId));

        Assert.Contains("2 turno(s)", ex.Message);
        Assert.True(_datos.Usuarios[0].Activo);
    }

    [Fact]
    public async Task DarDeBajaYReactivar_CuandoNoTienePendientes_EntoncesCambiaUsuarioYPerfil()
    {
        var alta = await Crear().AltaSecretariaAsync(new AltaSecretariaDto("Ana", "Ruiz", "ana@clinica.test", "clave2026", "L-1"));

        var baja = await Crear().DarDeBajaAsync(alta.UsuarioId);
        Assert.False(baja.Activo);
        Assert.False(_datos.Secretarias[0].Activo);

        var reactivado = await Crear().ReactivarAsync(alta.UsuarioId);
        Assert.True(reactivado.Activo);
        Assert.True(_datos.Secretarias[0].Activo);
    }

    [Fact]
    public async Task DarDeBaja_CuandoEsElPropioAdministrador_EntoncesLanzaDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() => Crear().DarDeBajaAsync(AdminId));
    }

    [Fact]
    public async Task RestablecerContrasena_CuandoEsPersonalActivo_EntoncesGuardaElNuevoHash()
    {
        var alta = await Crear().AltaOdontologoAsync(Odontologo());

        await Crear().RestablecerContrasenaAsync(alta.UsuarioId, new RestablecerContrasenaDto("provisoria1"));

        Assert.Equal("hash:provisoria1", _datos.Usuarios[0].PasswordHash);
        await Assert.ThrowsAsync<DomainException>(() =>
            Crear().RestablecerContrasenaAsync(alta.UsuarioId, new RestablecerContrasenaDto("debil")));
    }

    [Fact]
    public async Task RestablecerContrasena_CuandoEsUnPaciente_EntoncesNoLoEncuentra()
    {
        _datos.Usuarios.Add(AsignadorId.ConId(new Usuario("Juan", "Pérez", "p@correo.test", "hash:x", RolUsuario.Paciente), 500));

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear().RestablecerContrasenaAsync(500, new RestablecerContrasenaDto("provisoria1")));
    }

    [Fact]
    public async Task Operaciones_CuandoNoEsAdministrador_EntoncesLanzanAccesoDenegado()
    {
        var servicio = Crear(FakeUsuarioActual.Secretaria());

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => servicio.ListarAsync(false));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => servicio.AltaOdontologoAsync(Odontologo()));
    }

    // ---------- Fakes ----------

    private sealed class FakeHasherPersonal : IPasswordHasher
    {
        public string Hashear(string password) => $"hash:{password}";
        public bool Verificar(string password, string hash) => hash == $"hash:{password}";
    }

    private sealed class FakeTransaccionesPersonal : IEjecutorTransacciones
    {
        public Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default) => operacion();
    }

    /// <summary>Repositorios, consulta y unidad de trabajo en memoria; al guardar asigna Ids.</summary>
    private sealed class FakePersonal : IPersonalRepository, IUsuarioRepository, IConsultaPersonal, IUnitOfWork
    {
        private int _siguienteId = 100;
        public List<Usuario> Usuarios { get; } = new();
        public List<OdontologoPerfil> Odontologos { get; } = new();
        public List<SecretariaPerfil> Secretarias { get; } = new();
        public int TurnosPendientes { get; set; }

        public Task<int> GuardarCambiosAsync(CancellationToken ct = default)
        {
            foreach (var e in Usuarios.Cast<Entidad>().Concat(Odontologos).Concat(Secretarias).Where(e => e.Id == 0))
                AsignadorId.ConId(e, _siguienteId++);
            return Task.FromResult(1);
        }

        public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Usuarios.FirstOrDefault(u => u.Email == email));
        public Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));
        public Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Usuarios.Any(u => u.Email == email));
        public Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
        {
            Usuarios.Add(usuario);
            return Task.CompletedTask;
        }

        public Task<Usuario?> ObtenerUsuarioIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default) =>
            ObtenerPorIdAsync(usuarioId, ct);
        public Task<OdontologoPerfil?> ObtenerOdontologoIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default) =>
            Task.FromResult(Odontologos.FirstOrDefault(o => o.UsuarioId == usuarioId));
        public Task<SecretariaPerfil?> ObtenerSecretariaIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default) =>
            Task.FromResult(Secretarias.FirstOrDefault(s => s.UsuarioId == usuarioId));
        public Task<bool> ExisteMatriculaAsync(string matricula, CancellationToken ct = default) =>
            Task.FromResult(Odontologos.Any(o => o.Matricula == matricula));
        public Task<bool> ExisteLegajoAsync(string legajo, CancellationToken ct = default) =>
            Task.FromResult(Secretarias.Any(s => s.Legajo == legajo));
        public Task AgregarOdontologoAsync(OdontologoPerfil perfil, CancellationToken ct = default)
        {
            Odontologos.Add(perfil);
            return Task.CompletedTask;
        }
        public Task AgregarSecretariaAsync(SecretariaPerfil perfil, CancellationToken ct = default)
        {
            Secretarias.Add(perfil);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<PersonalDto>> ListarAsync(bool inactivos, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PersonalDto>>(Usuarios.Select(ADto).ToList());
        public Task<PersonalDto?> ObtenerAsync(int usuarioId, CancellationToken ct = default) =>
            Task.FromResult(Usuarios.Where(u => u.Id == usuarioId).Select(ADto).FirstOrDefault());
        public Task<int> ContarTurnosPendientesAsync(int odontologoId, DateOnly desde, CancellationToken ct = default) =>
            Task.FromResult(TurnosPendientes);

        private PersonalDto ADto(Usuario u)
        {
            var od = Odontologos.FirstOrDefault(o => o.UsuarioId == u.Id);
            var sec = Secretarias.FirstOrDefault(s => s.UsuarioId == u.Id);
            return new PersonalDto(u.Id, u.Nombre, u.Apellido, u.Email, u.Roles.Select(r => r.Rol).ToList(),
                od?.Id, od?.Matricula, od?.Especialidad, sec?.Id, sec?.Legajo, u.Activo, u.FechaBaja);
        }
    }
}
