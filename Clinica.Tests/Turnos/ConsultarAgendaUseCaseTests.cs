using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class ConsultarAgendaUseCaseTests
{
    private const int Odontologo = 1;
    private static readonly DateOnly Lunes = new(2026, 11, 30);

    private readonly FakeTurnos _turnos = new();
    private readonly FakeConsultaPerfiles _perfiles = new();

    public ConsultarAgendaUseCaseTests()
    {
        _perfiles.NombresPacientes[10] = "Gómez, Ana";
        _perfiles.NombresPacientes[11] = "Ruiz, Carlos";
    }

    private ConsultarAgendaUseCase Crear(FakeUsuarioActual usuario) => new(_turnos, _perfiles, usuario);

    private Turno Programado(string inicio, int pacienteId = 10, int odontologoId = Odontologo, DateOnly? fecha = null)
    {
        var horaInicio = TimeOnly.Parse(inicio);
        return _turnos.Sembrar(Turno.CrearProgramado(
            odontologoId, pacienteId, fecha ?? Lunes, horaInicio, horaInicio.AddMinutes(30),
            null, OrigenCreacion.TelefonoSecretaria, 99));
    }

    private Turno EntreTurno(int orden, string nombre = "Juan Pérez", int? pacienteId = null) =>
        _turnos.Sembrar(Turno.CrearEntreTurno(
            Odontologo, Lunes, orden, pacienteId, nombre, "1155554444", null, null, OrigenCreacion.PresencialSecretaria, 99));

    // ---------- Orden ----------

    [Fact]
    public async Task Ejecutar_CuandoHayProgramadosYEntreTurnos_EntoncesProgramadosPorHoraYEntreTurnosAlFinalPorOrden()
    {
        EntreTurno(2, "Segundo");
        Programado("11:00");
        EntreTurno(1, "Primero");
        Programado("09:00", pacienteId: 11);

        var agenda = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes);

        var resumen = agenda.Turnos
            .Select(t => t.Turno.Tipo == TipoTurno.Programado ? t.Turno.HoraInicio : $"ET{t.Turno.OrdenEntreTurno}")
            .ToArray();
        Assert.Equal(new[] { "09:00", "11:00", "ET1", "ET2" }, resumen);
        Assert.Equal(Odontologo, agenda.OdontologoId);
        Assert.Equal(Lunes, agenda.Fecha);
    }

    [Fact]
    public async Task Ejecutar_CuandoHayTurnosDeOtroDiaUOtroOdontologo_EntoncesNoLosIncluye()
    {
        Programado("09:00");
        Programado("10:00", fecha: Lunes.AddDays(1));
        Programado("11:00", odontologoId: 2);

        var agenda = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes);

        Assert.Equal("09:00", Assert.Single(agenda.Turnos).Turno.HoraInicio);
    }

    [Fact]
    public async Task Ejecutar_CuandoNoHayTurnos_EntoncesDevuelveAgendaVacia()
    {
        var agenda = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes);

        Assert.Empty(agenda.Turnos);
    }

    // ---------- Cancelados ----------

    [Fact]
    public async Task Ejecutar_CuandoHayCancelados_EntoncesPorDefectoNoSeMuestran()
    {
        Programado("09:00");
        Programado("10:00").Cancelar("No viene", 50);

        var agenda = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes);

        Assert.Equal("09:00", Assert.Single(agenda.Turnos).Turno.HoraInicio);
    }

    [Fact]
    public async Task Ejecutar_CuandoSePidenLosCancelados_EntoncesSeIncluyen()
    {
        Programado("09:00");
        Programado("10:00").Cancelar("No viene", 50);

        var agenda = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes, incluirCancelados: true);

        Assert.Equal(2, agenda.Turnos.Count);
    }

    [Fact]
    public async Task Ejecutar_CuandoHayAusentesOFinalizados_EntoncesSeMuestran()
    {
        Programado("09:00").MarcarAusente();
        var finalizado = Programado("10:00");
        finalizado.Iniciar();
        finalizado.Finalizar();

        var agenda = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes);

        Assert.Equal(
            new[] { EstadoTurno.Ausente, EstadoTurno.Finalizado },
            agenda.Turnos.Select(t => t.Turno.Estado).ToArray());
    }

    // ---------- Nombre del paciente ----------

    [Fact]
    public async Task Ejecutar_CuandoElTurnoTieneFicha_EntoncesMuestraElNombreDeLaFicha()
    {
        Programado("09:00", pacienteId: 10);

        var item = Assert.Single((await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes)).Turnos);

        Assert.Equal("Gómez, Ana", item.NombrePaciente);
        Assert.True(item.TieneFicha);
    }

    [Fact]
    public async Task Ejecutar_CuandoElEntreTurnoNoTieneFicha_EntoncesMuestraElNombreProvisorio()
    {
        EntreTurno(1, "Juan Pérez");

        var item = Assert.Single((await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes)).Turnos);

        Assert.Equal("Juan Pérez", item.NombrePaciente);
        Assert.False(item.TieneFicha);
    }

    [Fact]
    public async Task Ejecutar_CuandoElEntreTurnoFueVinculado_EntoncesMuestraElNombreDeLaFicha()
    {
        EntreTurno(1, "Juancito").VincularPaciente(11);

        var item = Assert.Single((await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Odontologo, Lunes)).Turnos);

        Assert.Equal("Ruiz, Carlos", item.NombrePaciente);
        Assert.True(item.TieneFicha);
    }

    // ---------- Permisos ----------

    [Fact]
    public async Task Ejecutar_CuandoElOdontologoConsultaSuAgenda_EntoncesSePermite()
    {
        Programado("09:00");

        var agenda = await Crear(FakeUsuarioActual.Odontologo(Odontologo)).EjecutarAsync(Odontologo, Lunes);

        Assert.Single(agenda.Turnos);
    }

    [Fact]
    public async Task Ejecutar_CuandoElOdontologoConsultaOtraAgenda_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(odontologoId: 2)).EjecutarAsync(Odontologo, Lunes));
    }

    [Fact]
    public async Task Ejecutar_CuandoLoConsultaUnPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(10)).EjecutarAsync(Odontologo, Lunes));
    }

    [Fact]
    public async Task Ejecutar_CuandoLoConsultaElAdministrador_EntoncesSePermite()
    {
        Programado("09:00");

        var agenda = await Crear(FakeUsuarioActual.Administrador()).EjecutarAsync(Odontologo, Lunes);

        Assert.Single(agenda.Turnos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Ejecutar_CuandoElOdontologoNoEsValido_EntoncesLanzaDomainException(int odontologoId)
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(odontologoId, Lunes));
    }
}
