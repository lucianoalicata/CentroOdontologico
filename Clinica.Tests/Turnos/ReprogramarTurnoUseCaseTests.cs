using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class ReprogramarTurnoUseCaseTests
{
    private const int Odontologo = 1;
    private const int Paciente = 10;
    private static readonly DateOnly Lunes = new(2026, 11, 30);

    private readonly FakeTurnos _turnos = new();
    private readonly FakeHorarios _horarios = new();
    private readonly FakeConsultaPerfiles _perfiles = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 27, 10, 0, 0));
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeTransaccionesTurnos _transacciones = new();

    public ReprogramarTurnoUseCaseTests()
    {
        _perfiles.OdontologosActivos.Add(Odontologo);
        _perfiles.PacientesActivos.Add(Paciente);
        _horarios.Lista.Add(new HorarioDisponible(Odontologo, DiaSemana.Lunes, new TimeOnly(9, 0), new TimeOnly(11, 0), 30));
    }

    private ReprogramarTurnoUseCase Crear(FakeUsuarioActual usuario) =>
        new(_turnos, new ProgramarTurnoUseCase(_turnos, _horarios, _perfiles, usuario, _reloj, _uow),
            usuario, _reloj, _transacciones, _uow);

    private Turno Original(string hora = "09:00") =>
        _turnos.Sembrar(Turno.CrearProgramado(Odontologo, Paciente, Lunes, TimeOnly.Parse(hora),
            TimeOnly.Parse(hora).AddMinutes(30), "Control", OrigenCreacion.TelefonoSecretaria, 99));

    [Fact]
    public async Task Ejecutar_CuandoLaFranjaEstaLibre_EntoncesCreaElNuevoYVinculaAmbos()
    {
        var original = Original();

        var nuevo = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(original.Id, new ReprogramarTurnoDto(Lunes, "10:30"));

        Assert.Equal("10:30", nuevo.HoraInicio);
        Assert.Equal(original.Id, nuevo.TurnoOriginalId);
        Assert.Equal("Control", nuevo.Motivo);
        Assert.Equal(EstadoTurno.Cancelado, original.Estado);
        Assert.Equal(Turno.MotivoReprogramacion, original.MotivoCancelacion);
        Assert.Equal(nuevo.Id, original.ReprogramadoATurnoId);
        Assert.Equal(1, _transacciones.Ejecutadas);
    }

    [Fact]
    public async Task Ejecutar_CuandoSeCorreAUnHorarioQueSeSuperponeConElPropio_EntoncesLoPermite()
    {
        var original = Original("09:00");

        var nuevo = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(original.Id, new ReprogramarTurnoDto(Lunes, "09:00"));

        Assert.NotEqual(original.Id, nuevo.Id);
        Assert.Equal(EstadoTurno.Pendiente, nuevo.Estado);
    }

    [Fact]
    public async Task Ejecutar_CuandoLaFranjaNoEstaDisponible_EntoncesLanzaDomainException()
    {
        var original = Original();

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(original.Id, new ReprogramarTurnoDto(Lunes, "15:00")));
    }

    [Fact]
    public async Task Ejecutar_CuandoElTurnoNoEstaPendiente_EntoncesLanzaDomainException()
    {
        var original = Original();
        original.Cancelar("Viaje", 99);

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(original.Id, new ReprogramarTurnoDto(Lunes, "10:30")));
    }

    [Fact]
    public async Task Ejecutar_CuandoEsOdontologoDeOtraAgendaOPaciente_EntoncesLanzaAccesoDenegado()
    {
        var original = Original();

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(7)).EjecutarAsync(original.Id, new ReprogramarTurnoDto(Lunes, "10:30")));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).EjecutarAsync(original.Id, new ReprogramarTurnoDto(Lunes, "10:30")));
    }

    private sealed class FakeTransaccionesTurnos : IEjecutorTransacciones
    {
        public int Ejecutadas { get; private set; }

        public Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default)
        {
            Ejecutadas++;
            return operacion();
        }
    }
}
