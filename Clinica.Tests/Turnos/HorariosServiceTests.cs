using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class HorariosServiceTests
{
    private const int Odontologo = 1;

    private readonly FakeHorarios _horarios = new();
    private readonly FakeConsultaPerfiles _perfiles = new();
    private readonly FakeUnitOfWork _uow = new();

    public HorariosServiceTests()
    {
        _perfiles.OdontologosActivos.Add(Odontologo);
        _perfiles.OdontologosActivos.Add(2);
    }

    private HorariosService Crear(FakeUsuarioActual usuario) => new(_horarios, _perfiles, usuario, _uow);

    private static GuardarHorarioDto Franja(string inicio = "09:00", string fin = "12:00", DiaSemana dia = DiaSemana.Lunes) =>
        new(dia, inicio, fin, 30);

    private HorarioDisponible Sembrar(int odontologoId = Odontologo, int id = 10)
    {
        var horario = AsignadorId.ConId(
            new HorarioDisponible(odontologoId, DiaSemana.Lunes, new TimeOnly(9, 0), new TimeOnly(12, 0), 30), id);
        _horarios.Lista.Add(horario);
        return horario;
    }

    [Fact]
    public async Task Crear_CuandoElOdontologoCargaSuFranja_EntoncesLaGuarda()
    {
        var creado = await Crear(FakeUsuarioActual.Odontologo(Odontologo)).CrearAsync(Odontologo, Franja());

        Assert.Equal("09:00", creado.HoraInicio);
        Assert.Single(_horarios.Lista);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task Crear_CuandoElOdontologoCargaLaAgendaDeOtro_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(Odontologo)).CrearAsync(2, Franja()));
    }

    [Fact]
    public async Task Crear_CuandoSeSolapa_EntoncesLanzaDomainException()
    {
        Sembrar();

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).CrearAsync(Odontologo, Franja("11:00", "13:00")));
    }

    [Fact]
    public async Task Actualizar_CuandoCambiaElHorario_EntoncesNoSeSolapaConsigoMisma()
    {
        Sembrar();

        var actualizado = await Crear(FakeUsuarioActual.Secretaria())
            .ActualizarAsync(Odontologo, 10, Franja("10:00", "13:00"));

        Assert.Equal("13:00", actualizado.HoraFin);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task Actualizar_CuandoLaFranjaEsDeOtroOdontologo_EntoncesLanzaNoEncontrado()
    {
        Sembrar(odontologoId: 2);

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).ActualizarAsync(Odontologo, 10, Franja()));
    }

    [Fact]
    public async Task Eliminar_CuandoEsSuya_EntoncesLaDaDeBaja()
    {
        var horario = Sembrar();

        await Crear(FakeUsuarioActual.Odontologo(Odontologo)).EliminarAsync(Odontologo, 10);

        Assert.False(horario.Activo);
        Assert.Equal(1, _uow.Guardados);
    }
}
