using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Identidad;

public class PacienteServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private readonly FakePacientes _pacientes = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeTurnosPaciente _turnos = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 30, 10, 0, 0));
    private readonly PacienteService _sut;

    public PacienteServiceTests()
    {
        _sut = new PacienteService(_pacientes, _uow, _turnos, _reloj);
    }

    [Fact]
    public async Task ObtenerPorId_CuandoNoExiste_EntoncesLanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _sut.ObtenerPorIdAsync(99));
    }

    [Fact]
    public async Task Actualizar_CuandoExiste_EntoncesModificaDatosYGuarda()
    {
        var paciente = ConId(new PacientePerfil("Juan", "Pérez", "30111222", "3811111111", new DateOnly(1990, 5, 10), Hoy), 1);
        _pacientes.Lista.Add(paciente);

        var dto = new ActualizarPacienteDto("Juan Carlos", "Pérez", "3812222222", new DateOnly(1990, 5, 10), "Av. Sarmiento 500");
        var actualizado = await _sut.ActualizarAsync(1, dto);

        Assert.Equal("Juan Carlos", actualizado.Nombre);
        Assert.Equal("3812222222", actualizado.Telefono);
        Assert.Equal("Av. Sarmiento 500", actualizado.Domicilio);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task DarDeBaja_CuandoExiste_EntoncesDesactivaYGuarda()
    {
        var paciente = ConId(new PacientePerfil("María", "López", "12345678", "3813333333", new DateOnly(1985, 3, 20), Hoy), 2);
        _pacientes.Lista.Add(paciente);

        await _sut.DarDeBajaAsync(2);

        Assert.False(paciente.Activo);
        Assert.NotNull(paciente.FechaBaja);
        Assert.Equal(1, _uow.Guardados);
        Assert.Equal(Hoy, _turnos.ConsultadoDesde);
    }

    [Theory]
    [InlineData(1, "un turno pendiente")]
    [InlineData(3, "3 turnos pendientes")]
    public async Task DarDeBaja_CuandoTieneTurnosPendientes_EntoncesLanzaDomainExceptionYNoLoDesactiva(
        int pendientes, string mensaje)
    {
        var paciente = ConId(new PacientePerfil("María", "López", "12345678", "3813333333", new DateOnly(1985, 3, 20), Hoy), 2);
        _pacientes.Lista.Add(paciente);
        _turnos.Pendientes[2] = pendientes;

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.DarDeBajaAsync(2));

        Assert.Contains(mensaje, ex.Message);
        Assert.True(paciente.Activo);
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Actualizar_CuandoLaFechaDeNacimientoEsPosteriorAHoyEnLaClinica_EntoncesLanzaDomainException()
    {
        _pacientes.Lista.Add(ConId(new PacientePerfil("Juan", "Pérez", "30111222", "3811111111", new DateOnly(1990, 5, 10), Hoy), 1));
        var dto = new ActualizarPacienteDto("Juan", "Pérez", "3811111111", Hoy.AddDays(1), null);

        await Assert.ThrowsAsync<DomainException>(() => _sut.ActualizarAsync(1, dto));
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task BuscarPaginado_CuandoSePidenLosInactivos_EntoncesDevuelveSoloLosDadosDeBaja()
    {
        var activo = ConId(new PacientePerfil("Juan", "Pérez", "30111222", "3811111111", new DateOnly(1990, 5, 10), Hoy), 1);
        var inactivo = ConId(new PacientePerfil("María", "López", "12345678", "3813333333", new DateOnly(1985, 3, 20), Hoy), 2);
        inactivo.Desactivar();
        _pacientes.Lista.AddRange([activo, inactivo]);

        var resultado = await _sut.BuscarPaginadoAsync(null, inactivos: true, 1, 10);

        var item = Assert.Single(resultado.Items);
        Assert.Equal(2, item.Id);
        Assert.False(item.Activo);
        Assert.NotNull(item.FechaBaja);
    }

    [Fact]
    public async Task Reactivar_CuandoEstaDadoDeBaja_EntoncesReactivaYGuarda()
    {
        var paciente = ConId(new PacientePerfil("María", "López", "12345678", "3813333333", new DateOnly(1985, 3, 20), Hoy), 2);
        paciente.Desactivar();
        _pacientes.Lista.Add(paciente);

        var reactivado = await _sut.ReactivarAsync(2);

        Assert.True(reactivado.Activo);
        Assert.Null(paciente.FechaBaja);
        Assert.Equal(1, _uow.Guardados);
    }

    private static T ConId<T>(T entidad, int id) where T : Entidad
    {
        typeof(Entidad).GetProperty(nameof(Entidad.Id))!.SetValue(entidad, id);
        return entidad;
    }

    private class FakePacientes : IPacienteRepository
    {
        public List<PacientePerfil> Lista { get; } = new();

        public Task AgregarAsync(PacientePerfil paciente, CancellationToken ct = default)
        {
            Lista.Add(paciente);
            return Task.CompletedTask;
        }

        public Task<PacientePerfil?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Id == id && p.Activo));

        public Task<PacientePerfil?> ObtenerPorIdIncluyendoInactivosAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Id == id));

        public Task<PacientePerfil?> ObtenerPorDniIncluyendoInactivosAsync(string dni, CancellationToken ct = default) =>
            Task.FromResult(Lista.FirstOrDefault(p => p.Dni == dni));

        public Task<ResultadoPaginado<PacientePerfil>> BuscarPaginadoAsync(
            string? filtro, bool inactivos, int pageIndex, int pageSize, CancellationToken ct = default)
        {
            var items = Lista.Where(p => p.Activo != inactivos).ToList();
            return Task.FromResult(new ResultadoPaginado<PacientePerfil>(items, items.Count, pageIndex, pageSize));
        }
    }

    private class FakeTurnosPaciente : IConsultaTurnosPaciente
    {
        public Dictionary<int, int> Pendientes { get; } = new();
        public DateOnly? ConsultadoDesde { get; private set; }

        public Task<int> ContarTurnosPendientesAsync(int pacienteId, DateOnly desde, CancellationToken ct = default)
        {
            ConsultadoDesde = desde;
            return Task.FromResult(Pendientes.GetValueOrDefault(pacienteId));
        }
    }

    private class FakeUnitOfWork : IUnitOfWork
    {
        public int Guardados { get; private set; }
        public Task<int> GuardarCambiosAsync(CancellationToken ct = default)
        {
            Guardados++;
            return Task.FromResult(1);
        }
    }
}