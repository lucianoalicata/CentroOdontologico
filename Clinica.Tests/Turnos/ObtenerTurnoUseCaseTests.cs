using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class ObtenerTurnoUseCaseTests
{
    private const int Odontologo = 1;
    private const int Paciente = 10;
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private readonly FakeTurnos _turnos = new();
    private readonly FakeConsultaPerfiles _perfiles = new();

    public ObtenerTurnoUseCaseTests()
    {
        _perfiles.NombresPacientes[Paciente] = "Gómez, Ana";
    }

    private ObtenerTurnoUseCase Crear(FakeUsuarioActual usuario) => new(_turnos, _perfiles, usuario);

    private Turno Programado(int odontologoId = Odontologo, int pacienteId = Paciente) =>
        _turnos.Sembrar(Turno.CrearProgramado(
            odontologoId, pacienteId, Hoy, new TimeOnly(9, 0), new TimeOnly(9, 30),
            "Control", OrigenCreacion.TelefonoSecretaria, 99));

    [Fact]
    public async Task Ejecutar_CuandoElOdontologoConsultaUnTurnoPropio_EntoncesDevuelveElTurnoConElNombreDeLaFicha()
    {
        var turno = Programado();

        var resultado = await Crear(FakeUsuarioActual.Odontologo(Odontologo)).EjecutarAsync(turno.Id);

        Assert.Equal(turno.Id, resultado.Turno.Id);
        Assert.Equal("Gómez, Ana", resultado.NombrePaciente);
        Assert.True(resultado.TieneFicha);
    }

    [Fact]
    public async Task Ejecutar_CuandoEsUnEntreTurnoSinFicha_EntoncesUsaElNombreProvisorio()
    {
        var turno = _turnos.Sembrar(Turno.CrearEntreTurno(
            Odontologo, Hoy, 1, null, "Juan Pérez", "1155554444", null, null, OrigenCreacion.PresencialSecretaria, 99));

        var resultado = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(turno.Id);

        Assert.Equal("Juan Pérez", resultado.NombrePaciente);
        Assert.False(resultado.TieneFicha);
    }

    [Fact]
    public async Task Ejecutar_CuandoElOdontologoConsultaUnTurnoDeOtraAgenda_EntoncesLanzaAccesoDenegado()
    {
        var turno = Programado(odontologoId: 2);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(Odontologo)).EjecutarAsync(turno.Id));
    }

    [Fact]
    public async Task Ejecutar_CuandoElPacienteConsultaSuPropioTurno_EntoncesSePermite()
    {
        var turno = Programado();

        var resultado = await Crear(FakeUsuarioActual.Paciente(Paciente)).EjecutarAsync(turno.Id);

        Assert.Equal(turno.Id, resultado.Turno.Id);
    }

    [Fact]
    public async Task Ejecutar_CuandoElPacienteConsultaUnTurnoAjeno_EntoncesLanzaAccesoDenegado()
    {
        var turno = Programado(pacienteId: 25);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).EjecutarAsync(turno.Id));
    }

    [Fact]
    public async Task Ejecutar_CuandoElTurnoNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(999));
    }
}
