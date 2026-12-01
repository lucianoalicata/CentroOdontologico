using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class AccionesTurnoServiceTests
{
    private const int Odontologo = 1;
    private const int Paciente = 10;
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private readonly FakeTurnos _turnos = new();
    private readonly FakeConsultaPerfiles _perfiles = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 30, 10, 0, 0));
    private readonly FakeUnitOfWork _uow = new();

    public AccionesTurnoServiceTests()
    {
        _perfiles.PacientesActivos.Add(Paciente);
        _perfiles.PacientesActivos.Add(25);
    }

    private AccionesTurnoService Crear(FakeUsuarioActual usuario) =>
        new(_turnos, _perfiles, usuario, _reloj, _uow);

    private Turno Programado(DateOnly? fecha = null, int odontologoId = Odontologo, int pacienteId = Paciente) =>
        _turnos.Sembrar(Turno.CrearProgramado(
            odontologoId, pacienteId, fecha ?? Hoy, new TimeOnly(11, 0), new TimeOnly(11, 30),
            null, OrigenCreacion.TelefonoSecretaria, 99));

    private Turno EntreTurnoSinFicha() =>
        _turnos.Sembrar(Turno.CrearEntreTurno(
            Odontologo, Hoy, 1, null, "Juan Pérez", "1155554444", null, null, OrigenCreacion.PresencialSecretaria, 99));

    // ---------- Cancelar ----------

    [Fact]
    public async Task Cancelar_CuandoLoHaceLaSecretaria_EntoncesRegistraMotivoYAutorYGuarda()
    {
        var turno = Programado(Hoy.AddDays(2));

        var resultado = await Crear(FakeUsuarioActual.Secretaria(usuarioId: 50))
            .CancelarAsync(turno.Id, "El paciente avisó que no viene");

        Assert.Equal(EstadoTurno.Cancelado, resultado.Estado);
        Assert.Equal("El paciente avisó que no viene", resultado.MotivoCancelacion);
        Assert.Equal(50, turno.CanceladoPor);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task Cancelar_CuandoElPacienteCancelaSuPropioTurno_EntoncesSePermite()
    {
        var turno = Programado(Hoy.AddDays(1));

        var resultado = await Crear(FakeUsuarioActual.Paciente(Paciente, usuarioId: 80))
            .CancelarAsync(turno.Id, "Me surgió un viaje");

        Assert.Equal(EstadoTurno.Cancelado, resultado.Estado);
        Assert.Equal(80, turno.CanceladoPor);
    }

    [Fact]
    public async Task Cancelar_CuandoElPacienteCancelaConMenosDe24Horas_EntoncesLanzaDomainExceptionYNoGuarda()
    {
        var turno = Programado(Hoy); // hoy a las 11:00, son las 10:00

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).CancelarAsync(turno.Id, "Me surgió un viaje"));

        Assert.Contains("24 horas", ex.Message);
        Assert.Equal(EstadoTurno.Pendiente, turno.Estado);
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Cancelar_CuandoLaSecretariaCancelaConMenosDe24Horas_EntoncesSePermite()
    {
        var turno = Programado(Hoy);

        var resultado = await Crear(FakeUsuarioActual.Secretaria()).CancelarAsync(turno.Id, "Avisó por teléfono");

        Assert.Equal(EstadoTurno.Cancelado, resultado.Estado);
    }

    [Fact]
    public async Task Cancelar_CuandoElPacienteIntentaCancelarUnTurnoAjeno_EntoncesLanzaAccesoDenegado()
    {
        var turno = Programado(pacienteId: 25);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).CancelarAsync(turno.Id, "Motivo"));
        Assert.Equal(EstadoTurno.Pendiente, turno.Estado);
    }

    [Fact]
    public async Task Cancelar_CuandoElOdontologoCancelaUnTurnoDeOtraAgenda_EntoncesLanzaAccesoDenegado()
    {
        var turno = Programado(odontologoId: 2);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(Odontologo)).CancelarAsync(turno.Id, "Motivo"));
    }

    [Fact]
    public async Task Cancelar_CuandoNoHayMotivo_EntoncesLanzaDomainExceptionYNoGuarda()
    {
        var turno = Programado();

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).CancelarAsync(turno.Id, "   "));
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Cancelar_CuandoLaFechaYaPaso_EntoncesLanzaDomainException()
    {
        var turno = Programado(Hoy.AddDays(-1));

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).CancelarAsync(turno.Id, "Motivo"));

        Assert.Contains("ausente", ex.Message);
    }

    [Fact]
    public async Task Cancelar_CuandoElTurnoNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).CancelarAsync(999, "Motivo"));
    }

    // ---------- Iniciar y finalizar ----------

    [Fact]
    public async Task Iniciar_CuandoElOdontologoIniciaUnTurnoDeHoyDeSuAgenda_EntoncesQuedaEnCurso()
    {
        var turno = Programado();

        var resultado = await Crear(FakeUsuarioActual.Odontologo(Odontologo)).IniciarAsync(turno.Id);

        Assert.Equal(EstadoTurno.EnCurso, resultado.Estado);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task Iniciar_CuandoElEntreTurnoNoTienePacienteVinculado_EntoncesLanzaDomainException()
    {
        var turno = EntreTurnoSinFicha();

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Odontologo(Odontologo)).IniciarAsync(turno.Id));

        Assert.Contains("paciente vinculado", ex.Message);
        Assert.Equal(0, _uow.Guardados);
    }

    [Fact]
    public async Task Iniciar_CuandoElTurnoNoEsDeHoy_EntoncesLanzaDomainException()
    {
        var turno = Programado(Hoy.AddDays(1));

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Odontologo(Odontologo)).IniciarAsync(turno.Id));
    }

    [Fact]
    public async Task Iniciar_CuandoLoIntentaUnPaciente_EntoncesLanzaAccesoDenegado()
    {
        var turno = Programado();

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).IniciarAsync(turno.Id));
    }

    [Fact]
    public async Task Finalizar_CuandoEstaEnCurso_EntoncesQuedaFinalizado()
    {
        var turno = Programado();
        var servicio = Crear(FakeUsuarioActual.Odontologo(Odontologo));
        await servicio.IniciarAsync(turno.Id);

        var resultado = await servicio.FinalizarAsync(turno.Id);

        Assert.Equal(EstadoTurno.Finalizado, resultado.Estado);
    }

    [Fact]
    public async Task Finalizar_CuandoTodaviaNoSeInicio_EntoncesLanzaDomainException()
    {
        var turno = Programado();

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Odontologo(Odontologo)).FinalizarAsync(turno.Id));
    }

    // ---------- Ausente ----------

    [Fact]
    public async Task MarcarAusente_CuandoEsUnTurnoDeHoyPendiente_EntoncesQuedaAusente()
    {
        var turno = Programado();

        var resultado = await Crear(FakeUsuarioActual.Secretaria()).MarcarAusenteAsync(turno.Id);

        Assert.Equal(EstadoTurno.Ausente, resultado.Estado);
    }

    [Fact]
    public async Task MarcarAusente_CuandoEsDeUnDiaAnteriorQueQuedoPendiente_EntoncesSePermite()
    {
        var turno = Programado(Hoy.AddDays(-3));

        var resultado = await Crear(FakeUsuarioActual.Secretaria()).MarcarAusenteAsync(turno.Id);

        Assert.Equal(EstadoTurno.Ausente, resultado.Estado);
    }

    [Fact]
    public async Task MarcarAusente_CuandoElTurnoEsFuturo_EntoncesLanzaDomainException()
    {
        var turno = Programado(Hoy.AddDays(1));

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).MarcarAusenteAsync(turno.Id));
    }

    // ---------- Vincular paciente ----------

    [Fact]
    public async Task VincularPaciente_CuandoElEntreTurnoNoTeniaFicha_EntoncesLaVinculaYPermiteIniciar()
    {
        var turno = EntreTurnoSinFicha();
        var servicio = Crear(FakeUsuarioActual.Odontologo(Odontologo));

        var vinculado = await servicio.VincularPacienteAsync(turno.Id, 25);
        var iniciado = await servicio.IniciarAsync(turno.Id);

        Assert.Equal(25, vinculado.PacienteId);
        Assert.Equal("Juan Pérez", vinculado.PacienteWalkInNombre);
        Assert.Equal(EstadoTurno.EnCurso, iniciado.Estado);
    }

    [Fact]
    public async Task VincularPaciente_CuandoElPacienteNoExiste_EntoncesLanzaNoEncontrado()
    {
        var turno = EntreTurnoSinFicha();

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).VincularPacienteAsync(turno.Id, 999));
        Assert.Null(turno.PacienteId);
    }

    [Fact]
    public async Task VincularPaciente_CuandoLoIntentaUnPaciente_EntoncesLanzaAccesoDenegado()
    {
        var turno = EntreTurnoSinFicha();

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).VincularPacienteAsync(turno.Id, Paciente));
    }

    [Fact]
    public async Task VincularPaciente_CuandoElTurnoEstaCancelado_EntoncesLanzaDomainException()
    {
        var turno = EntreTurnoSinFicha();
        turno.Cancelar("No vino", 50);

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).VincularPacienteAsync(turno.Id, 25));
    }

    // ---------- Administrador ----------

    [Fact]
    public async Task Cancelar_CuandoLoHaceElAdministrador_EntoncesSePermiteEnCualquierAgenda()
    {
        var turno = Programado(odontologoId: 2);

        var resultado = await Crear(FakeUsuarioActual.Administrador()).CancelarAsync(turno.Id, "Reorganización");

        Assert.Equal(EstadoTurno.Cancelado, resultado.Estado);
    }

    // ---------- Llegada ----------

    [Fact]
    public async Task RegistrarLlegada_CuandoEsUnTurnoDeHoy_EntoncesGuardaLaHoraDeLaClinica()
    {
        var turno = Programado();

        var resultado = await Crear(FakeUsuarioActual.Secretaria()).RegistrarLlegadaAsync(turno.Id);

        Assert.Equal("10:00", resultado.HoraLlegada);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task RegistrarLlegada_CuandoElTurnoEsDeOtroDia_EntoncesLanzaDomainException()
    {
        var turno = Programado(Hoy.AddDays(1));

        await Assert.ThrowsAsync<DomainException>(() => Crear(FakeUsuarioActual.Secretaria()).RegistrarLlegadaAsync(turno.Id));
    }

    [Fact]
    public async Task RegistrarLlegada_CuandoEsOdontologoDeOtraAgenda_EntoncesLanzaAccesoDenegado()
    {
        var turno = Programado();

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(7)).RegistrarLlegadaAsync(turno.Id));
    }
}
