using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class ListarTurnosDePacienteUseCaseTests
{
    private const int Odontologo = 1;
    private const int Paciente = 10;
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private readonly FakeTurnos _turnos = new();
    private readonly FakeConsultaPerfiles _perfiles = new() { PacientesActivos = { Paciente } };

    private ListarTurnosDePacienteUseCase Crear(FakeUsuarioActual usuario) =>
        new(_turnos, _perfiles, usuario, new FakeReloj(Hoy.ToDateTime(new TimeOnly(8, 0))));

    private Turno Sembrar(int pacienteId, DateOnly fecha, int hora) =>
        _turnos.Sembrar(Turno.CrearProgramado(Odontologo, pacienteId, fecha, new TimeOnly(hora, 0),
            new TimeOnly(hora, 30), "Control", OrigenCreacion.PresencialSecretaria, 1));

    [Fact]
    public async Task Ejecutar_CuandoHayProximosYAnteriores_EntoncesListaPrimeroLosProximosSinOtrosPacientes()
    {
        var anterior = Sembrar(Paciente, Hoy.AddDays(-7), 9);
        var lejano = Sembrar(Paciente, Hoy.AddDays(10), 9);
        var cercano = Sembrar(Paciente, Hoy, 11);
        var cancelado = Sembrar(Paciente, Hoy.AddDays(3), 9);
        cancelado.Cancelar("Viaje", 1);
        Sembrar(99, Hoy.AddDays(1), 9);

        var turnos = await Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(Paciente);

        Assert.Equal([cercano.Id, lejano.Id], turnos.Where(t => t.EsProximo).Select(t => t.Id));
        Assert.Equal(4, turnos.Count);
        Assert.Contains(turnos, t => t.Id == anterior.Id && !t.EsProximo);
        Assert.Equal("11:00", turnos[0].HoraInicio);
        Assert.Equal("Odontólogo #1", turnos[0].Odontologo);
    }

    [Fact]
    public async Task Ejecutar_CuandoEsOdontologo_EntoncesVeTodosLosTurnosDelPaciente()
    {
        Sembrar(Paciente, Hoy.AddDays(1), 9);

        Assert.Single(await Crear(FakeUsuarioActual.Odontologo(7)).EjecutarAsync(Paciente));
    }

    [Fact]
    public async Task Ejecutar_CuandoElPacienteNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).EjecutarAsync(55));
    }

    [Fact]
    public async Task Ejecutar_CuandoEsPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).EjecutarAsync(Paciente));
    }
}
