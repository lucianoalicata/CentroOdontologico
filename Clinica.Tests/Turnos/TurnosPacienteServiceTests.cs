using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class TurnosPacienteServiceTests
{
    private const int Odontologo = 1;
    private const int Paciente = 10;
    private static readonly DateOnly Lunes = new(2026, 11, 30);

    private readonly FakeTurnos _turnos = new();
    private readonly FakeHorarios _horarios = new();
    private readonly FakeConsultaPerfiles _perfiles = new();
    // Lunes 30/11 a las 08:00: las franjas de 09:00 y 09:30 todavía no cumplen las 2 horas.
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 30, 8, 0, 0));
    private readonly FakeUnitOfWork _uow = new();

    public TurnosPacienteServiceTests()
    {
        _perfiles.OdontologosActivos.Add(Odontologo);
        _perfiles.PacientesActivos.Add(Paciente);
        _perfiles.Odontologos[Odontologo] = new OdontologoResumenDto(Odontologo, "Díaz, Carolina", "Odontología general");
        _horarios.Lista.Add(new HorarioDisponible(Odontologo, DiaSemana.Lunes, new TimeOnly(9, 0), new TimeOnly(11, 0), 30));
    }

    private TurnosPacienteService Crear(FakeUsuarioActual usuario) =>
        new(_turnos, _horarios, _perfiles,
            new ProgramarTurnoUseCase(_turnos, _horarios, _perfiles, usuario, _reloj, _uow),
            new AccionesTurnoService(_turnos, _perfiles, usuario, _reloj, _uow),
            usuario, _reloj);

    [Fact]
    public async Task ConsultarDisponibilidad_CuandoHoyHayFranjasSinAnticipacion_EntoncesLasExcluye()
    {
        var dias = await Crear(FakeUsuarioActual.Paciente(Paciente)).ConsultarDisponibilidadAsync(Odontologo, null, 8);

        Assert.Equal([Lunes, Lunes.AddDays(7)], dias.Select(d => d.Fecha));
        Assert.Equal(["10:00", "10:30"], dias[0].Franjas.Select(f => f.HoraInicio));
        Assert.Equal(4, dias[1].Franjas.Count);
    }

    [Fact]
    public async Task ConsultarDisponibilidad_CuandoLaFranjaEstaOcupada_EntoncesNoLaOfrece()
    {
        _turnos.Sembrar(Turno.CrearProgramado(Odontologo, 99, Lunes.AddDays(7), new TimeOnly(9, 0), new TimeOnly(9, 30),
            null, OrigenCreacion.TelefonoSecretaria, 1));

        var dias = await Crear(FakeUsuarioActual.Paciente(Paciente))
            .ConsultarDisponibilidadAsync(Odontologo, Lunes.AddDays(7), 1);

        Assert.DoesNotContain(Assert.Single(dias).Franjas, f => f.HoraInicio == "09:00");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    public async Task ConsultarDisponibilidad_CuandoLosDiasEstanFueraDeRango_EntoncesLanzaDomainException(int dias)
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).ConsultarDisponibilidadAsync(Odontologo, null, dias));
    }

    [Fact]
    public async Task ConsultarDisponibilidad_CuandoNoEsPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).ConsultarDisponibilidadAsync(Odontologo, null, 7));
    }

    [Fact]
    public async Task Reservar_CuandoEligeUnaFranjaLibre_EntoncesCreaElTurnoWebParaSuFicha()
    {
        var turno = await Crear(FakeUsuarioActual.Paciente(Paciente))
            .ReservarAsync(new ReservarTurnoDto(Odontologo, Lunes.AddDays(7), "09:00", "Control"));

        Assert.Equal(Paciente, turno.PacienteId);
        Assert.Equal(OrigenCreacion.Web, turno.Origen);
    }

    [Fact]
    public async Task ListarMisTurnos_CuandoTieneProximosYAnteriores_EntoncesOrdenaYIndicaSiPuedeCancelar()
    {
        var anterior = _turnos.Sembrar(Turno.CrearProgramado(Odontologo, Paciente, Lunes.AddDays(-7), new TimeOnly(9, 0),
            new TimeOnly(9, 30), null, OrigenCreacion.Web, 1));
        anterior.Cancelar("No pudo venir", 1);
        var lejano = _turnos.Sembrar(Turno.CrearProgramado(Odontologo, Paciente, Lunes.AddDays(14), new TimeOnly(9, 0),
            new TimeOnly(9, 30), null, OrigenCreacion.Web, 1));
        var cercano = _turnos.Sembrar(Turno.CrearProgramado(Odontologo, Paciente, Lunes, new TimeOnly(10, 0),
            new TimeOnly(10, 30), null, OrigenCreacion.Web, 1));
        _turnos.Sembrar(Turno.CrearProgramado(Odontologo, 99, Lunes.AddDays(1), new TimeOnly(9, 0),
            new TimeOnly(9, 30), null, OrigenCreacion.Web, 1));

        var turnos = await Crear(FakeUsuarioActual.Paciente(Paciente)).ListarMisTurnosAsync();

        Assert.Equal([cercano.Id, lejano.Id, anterior.Id], turnos.Select(t => t.Id));
        Assert.False(turnos[0].PuedeCancelar); // faltan menos de 24 horas
        Assert.True(turnos[1].PuedeCancelar);
        Assert.False(turnos[2].EsProximo);
        Assert.Equal("Díaz, Carolina", turnos[0].Odontologo);
    }
}
