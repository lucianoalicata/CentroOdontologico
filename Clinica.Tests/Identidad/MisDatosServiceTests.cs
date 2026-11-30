using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Identidad;

public class MisDatosServiceTests
{
    private const int UsuarioId = 80;
    private const int PacienteId = 4;

    private readonly FakeUsuariosMisDatos _usuarios = new();
    private readonly FakePacientesMisDatos _pacientes = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly Usuario _cuenta;
    private readonly PacientePerfil _ficha;

    public MisDatosServiceTests()
    {
        _cuenta = AsignadorId.ConId(
            new Usuario("Juan", "Pérez", "juan@correo.test", "hash:clave123", RolUsuario.Paciente), UsuarioId);
        _ficha = AsignadorId.ConId(
            new PacientePerfil("Juan", "Pérez", "30111222", "3811111111", new DateOnly(1990, 5, 14), new DateOnly(2026, 11, 30)),
            PacienteId);
        _usuarios.Lista.Add(_cuenta);
        _pacientes.Lista.Add(_ficha);
    }

    private MisDatosService Servicio(FakeUsuarioActual? usuario = null) =>
        new(_usuarios, _pacientes, new FakeHasherMisDatos(), usuario ?? FakeUsuarioActual.Paciente(PacienteId, UsuarioId), _uow);

    [Fact]
    public async Task Obtener_CuandoEsElPaciente_EntoncesDevuelveFichaYEmail()
    {
        var datos = await Servicio().ObtenerAsync();

        Assert.Equal("30111222", datos.Dni);
        Assert.Equal("juan@correo.test", datos.Email);
        Assert.Equal("3811111111", datos.Telefono);
    }

    [Fact]
    public async Task ActualizarContacto_CuandoSoloCambiaElTelefono_EntoncesNoPideContrasena()
    {
        var datos = await Servicio().ActualizarContactoAsync(new ActualizarContactoDto("3812222222", "juan@correo.test"));

        Assert.Equal("3812222222", datos.Telefono);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task ActualizarContacto_CuandoCambiaElEmailConLaContrasena_EntoncesLoGuardaNormalizado()
    {
        var datos = await Servicio().ActualizarContactoAsync(
            new ActualizarContactoDto("3811111111", "Nuevo@Correo.test", "clave123"));

        Assert.Equal("nuevo@correo.test", datos.Email);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task ActualizarContacto_CuandoCambiaElEmailSinContrasenaCorrecta_EntoncesLanzaDomainException()
    {
        var ex = await Assert.ThrowsAsync<DomainException>(() => Servicio().ActualizarContactoAsync(
            new ActualizarContactoDto("3811111111", "nuevo@correo.test", "otra999")));

        Assert.Equal(MisDatosService.MensajeContrasenaIncorrecta, ex.Message);
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task ActualizarContacto_CuandoElEmailYaEstaUsado_EntoncesLanzaDomainException()
    {
        _usuarios.Lista.Add(new Usuario("Ana", "Gómez", "ana@correo.test", "hash:x1", RolUsuario.Paciente));

        var ex = await Assert.ThrowsAsync<DomainException>(() => Servicio().ActualizarContactoAsync(
            new ActualizarContactoDto("3811111111", "ana@correo.test", "clave123")));

        Assert.Equal("Ya existe una cuenta con ese email.", ex.Message);
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task CambiarContrasena_CuandoLaActualEsCorrecta_EntoncesGuardaElNuevoHash()
    {
        await Servicio().CambiarContrasenaAsync(new CambiarContrasenaDto("clave123", "nueva456"));

        Assert.Equal("hash:nueva456", _cuenta.PasswordHash);
        Assert.Equal(1, _uow.Guardados);
    }

    [Theory]
    [InlineData("incorrecta1", "nueva456")]
    [InlineData("clave123", "corta1")]
    [InlineData("clave123", "clave123")]
    public async Task CambiarContrasena_CuandoNoCumpleLasReglas_EntoncesLanzaDomainExceptionSinGuardar(
        string actual, string nueva)
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Servicio().CambiarContrasenaAsync(new CambiarContrasenaDto(actual, nueva)));

        Assert.Equal("hash:clave123", _cuenta.PasswordHash);
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Obtener_CuandoNoEsPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Servicio(FakeUsuarioActual.Secretaria()).ObtenerAsync());
    }

    // ---------- Fakes ----------

    private sealed class FakeHasherMisDatos : IPasswordHasher
    {
        public string Hashear(string password) => $"hash:{password}";
        public bool Verificar(string password, string hash) => hash == $"hash:{password}";
    }

    private sealed class FakeUsuariosMisDatos : IUsuarioRepository
    {
        public List<Usuario> Lista { get; } = new();

        public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(u => u.Email == email));
        public Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(u => u.Id == id));
        // Compara con las demás cuentas (la propia ya tiene el email nuevo asignado en memoria).
        public Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(Lista.Any(u => u.Email == email && u.Id != UsuarioId));
        public Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
        {
            Lista.Add(usuario);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePacientesMisDatos : IPacienteRepository
    {
        public List<PacientePerfil> Lista { get; } = new();

        public Task AgregarAsync(PacientePerfil paciente, CancellationToken ct = default)
        {
            Lista.Add(paciente);
            return Task.CompletedTask;
        }
        public Task<PacientePerfil?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Id == id));
        public Task<PacientePerfil?> ObtenerPorDniIncluyendoInactivosAsync(string dni, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Dni == dni));
        public Task<PacientePerfil?> ObtenerPorIdIncluyendoInactivosAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Id == id));
        public Task<ResultadoPaginado<PacientePerfil>> BuscarPaginadoAsync(
            string? filtro, bool inactivos, int pageIndex, int pageSize, CancellationToken ct = default) =>
            throw new NotImplementedException();
    }
}
