using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Identidad;

public class RegistrarCuentaPacienteUseCaseTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);
    private static readonly DateOnly Nacimiento = new(1990, 5, 14);

    private readonly FakeUsuariosRegistro _usuarios = new();
    private readonly FakePacientesRegistro _pacientes = new();
    private readonly FakeAuthRegistro _auth = new();
    private readonly FakeTransacciones _transacciones = new();
    private readonly FakeUnitOfWorkRegistro _uow;
    private readonly RegistrarCuentaPacienteUseCase _sut;

    public RegistrarCuentaPacienteUseCaseTests()
    {
        _uow = new FakeUnitOfWorkRegistro(_usuarios, _pacientes);
        _sut = new RegistrarCuentaPacienteUseCase(
            _usuarios, _pacientes, new FakeHasher(), _auth, _transacciones, _uow,
            new FakeReloj(new DateTime(2026, 11, 30, 10, 0, 0)));
    }

    private static RegistroPacienteDto Registro(
        string dni = "30111222", DateOnly? nacimiento = null, string email = "juan@correo.test",
        string password = "clave1234") =>
        new(email, password, "Juan", "Pérez", dni, "3815550001", nacimiento ?? Nacimiento);

    [Fact]
    public async Task Ejecutar_CuandoNoHayFicha_EntoncesCreaUsuarioYFichaVinculadosEnUnaTransaccion()
    {
        var sesion = await _sut.EjecutarAsync(Registro());

        var usuario = Assert.Single(_usuarios.Lista);
        Assert.True(usuario.TieneRol(RolUsuario.Paciente));
        Assert.Equal("hash:clave1234", usuario.PasswordHash);
        var ficha = Assert.Single(_pacientes.Lista);
        Assert.Equal(usuario.Id, ficha.UsuarioId);
        Assert.Equal(1, _transacciones.Ejecutadas);
        Assert.Equal("juan@correo.test", _auth.UltimoLogin?.Email);
        Assert.Equal("token", sesion.Token);
    }

    [Fact]
    public async Task Ejecutar_CuandoLaFichaExisteYLaFechaCoincide_EntoncesLaVinculaSinModificarSusDatos()
    {
        var ficha = new PacientePerfil("Juan Carlos", "Pérez", "30111222", "3810000000", Nacimiento, Hoy);
        _pacientes.Lista.Add(ficha);

        await _sut.EjecutarAsync(Registro());

        Assert.Single(_pacientes.Lista);
        var usuario = Assert.Single(_usuarios.Lista);
        Assert.Equal(usuario.Id, ficha.UsuarioId);
        Assert.Equal("Juan Carlos", usuario.Nombre);
        Assert.Equal("3810000000", ficha.Telefono);
    }

    [Fact]
    public async Task Ejecutar_CuandoLaFichaEstabaDadaDeBaja_EntoncesLaReactiva()
    {
        var ficha = new PacientePerfil("Juan", "Pérez", "30111222", "3810000000", Nacimiento, Hoy);
        ficha.Desactivar();
        _pacientes.Lista.Add(ficha);

        await _sut.EjecutarAsync(Registro());

        Assert.True(ficha.Activo);
        Assert.NotNull(ficha.UsuarioId);
    }

    [Fact]
    public async Task Ejecutar_CuandoLaFechaDeNacimientoNoCoincide_EntoncesLanzaDomainExceptionYNoCreaNada()
    {
        _pacientes.Lista.Add(new PacientePerfil("Juan", "Pérez", "30111222", "3810000000", Nacimiento, Hoy));

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            _sut.EjecutarAsync(Registro(nacimiento: Nacimiento.AddDays(1))));

        Assert.Equal(RegistrarCuentaPacienteUseCase.MensajeIdentidadNoConfirmada, ex.Message);
        Assert.Empty(_usuarios.Lista);
        Assert.Equal(0, _transacciones.Ejecutadas);
    }

    [Fact]
    public async Task Ejecutar_CuandoLaFichaYaTieneCuenta_EntoncesLanzaDomainException()
    {
        _pacientes.Lista.Add(new PacientePerfil("Juan", "Pérez", "30111222", "3810000000", Nacimiento, Hoy, usuarioId: 7));

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.EjecutarAsync(Registro()));

        Assert.Contains("Ya existe una cuenta para ese DNI", ex.Message);
    }

    [Fact]
    public async Task Ejecutar_CuandoElEmailYaEstaUsado_EntoncesLanzaDomainException()
    {
        _usuarios.Lista.Add(new Usuario("Otra", "Persona", "juan@correo.test", "hash", RolUsuario.Paciente));

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.EjecutarAsync(Registro(email: "Juan@Correo.test")));

        Assert.Equal("Ya existe una cuenta con ese email.", ex.Message);
        Assert.Empty(_pacientes.Lista);
    }

    [Theory]
    [InlineData("corta1")]
    [InlineData("soloLetrasLargas")]
    [InlineData("1234567890")]
    public async Task Ejecutar_CuandoLaContrasenaNoCumpleLaPolitica_EntoncesLanzaDomainException(string password)
    {
        await Assert.ThrowsAsync<DomainException>(() => _sut.EjecutarAsync(Registro(password: password)));
        Assert.Empty(_usuarios.Lista);
    }

    // ---------- Fakes ----------

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hashear(string password) => $"hash:{password}";
        public bool Verificar(string password, string hash) => hash == $"hash:{password}";
    }

    private sealed class FakeAuthRegistro : IAuthService
    {
        public LoginDto? UltimoLogin { get; private set; }

        public Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default)
        {
            UltimoLogin = dto;
            var sesion = new UsuarioSesionDto(1, "Juan", "Pérez", dto.Email, ["Paciente"], 1, null, null);
            return Task.FromResult(new AuthResponseDto("token", DateTime.UtcNow.AddHours(1), sesion));
        }

        public Task<UsuarioSesionDto> ObtenerSesionAsync(int usuarioId, CancellationToken ct = default) =>
            throw new NotImplementedException();
    }

    private sealed class FakeTransacciones : IEjecutorTransacciones
    {
        public int Ejecutadas { get; private set; }

        public Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default)
        {
            Ejecutadas++;
            return operacion();
        }
    }

    private sealed class FakeUsuariosRegistro : IUsuarioRepository
    {
        public List<Usuario> Lista { get; } = new();

        public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(u => u.Email == email));
        public Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(u => u.Id == id));
        public Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Lista.Any(u => u.Email == email));
        public Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
        {
            Lista.Add(usuario);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePacientesRegistro : IPacienteRepository
    {
        public List<PacientePerfil> Lista { get; } = new();

        public Task AgregarAsync(PacientePerfil paciente, CancellationToken ct = default)
        {
            Lista.Add(paciente);
            return Task.CompletedTask;
        }
        public Task<PacientePerfil?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Id == id && p.Activo));
        public Task<PacientePerfil?> ObtenerPorDniIncluyendoInactivosAsync(string dni, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Dni == dni));
        public Task<PacientePerfil?> ObtenerPorIdIncluyendoInactivosAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Id == id));
        public Task<ResultadoPaginado<PacientePerfil>> BuscarPaginadoAsync(
            string? filtro, bool inactivos, int pageIndex, int pageSize, CancellationToken ct = default) =>
            throw new NotImplementedException();
    }

    /// <summary>Al guardar, asigna Id a los usuarios nuevos (como haría la base).</summary>
    private sealed class FakeUnitOfWorkRegistro(FakeUsuariosRegistro usuarios, FakePacientesRegistro pacientes) : IUnitOfWork
    {
        private int _siguienteId = 100;

        public Task<int> GuardarCambiosAsync(CancellationToken ct = default)
        {
            foreach (var usuario in usuarios.Lista.Where(u => u.Id == 0))
                AsignadorId.ConId(usuario, _siguienteId++);
            foreach (var paciente in pacientes.Lista.Where(p => p.Id == 0))
                AsignadorId.ConId(paciente, _siguienteId++);
            return Task.FromResult(1);
        }
    }
}
