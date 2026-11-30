using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class HistorialTurnosServiceTests
{
    private static readonly DateOnly Desde = new(2026, 11, 1);
    private readonly FakeConsultaHistorial _consulta = new();

    private HistorialTurnosService Crear(FakeUsuarioActual usuario) => new(_consulta, usuario);

    private static FiltroHistorialTurnosDto Filtro(int dias = 30, int? odontologoId = null) =>
        new(Desde, Desde.AddDays(dias - 1), odontologoId);

    [Fact]
    public async Task Buscar_CuandoEsSecretaria_EntoncesRespetaElProfesionalPedido()
    {
        await Crear(FakeUsuarioActual.Secretaria()).BuscarAsync(Filtro(odontologoId: 3));

        Assert.Equal(3, _consulta.Ultimo?.OdontologoId);
    }

    [Fact]
    public async Task Buscar_CuandoEsOdontologoSinIndicarProfesional_EntoncesQuedaFijoEnSusTurnos()
    {
        await Crear(FakeUsuarioActual.Odontologo(7)).BuscarAsync(Filtro());

        Assert.Equal(7, _consulta.Ultimo?.OdontologoId);
    }

    [Fact]
    public async Task Buscar_CuandoElOdontologoPideOtraAgenda_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(7)).BuscarAsync(Filtro(odontologoId: 3)));
    }

    [Fact]
    public async Task Buscar_CuandoElRangoSuperaLos92Dias_EntoncesLanzaDomainException()
    {
        await Crear(FakeUsuarioActual.Secretaria()).BuscarAsync(Filtro(dias: 92));

        await Assert.ThrowsAsync<DomainException>(() => Crear(FakeUsuarioActual.Secretaria()).BuscarAsync(Filtro(dias: 93)));
    }

    [Fact]
    public async Task Buscar_CuandoHastaEsAnteriorADesde_EntoncesLanzaDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).BuscarAsync(new FiltroHistorialTurnosDto(Desde, Desde.AddDays(-1))));
    }

    [Fact]
    public async Task Buscar_CuandoSeIndicaObraSocial_EntoncesLaCoberturaEsObraSocialYSeNormalizaLaPagina()
    {
        await Crear(FakeUsuarioActual.Secretaria()).BuscarAsync(
            Filtro() with { ObraSocialId = 2, Paciente = "  ", PageIndex = 0, PageSize = 500 });

        Assert.Equal(FiltroCobertura.ObraSocial, _consulta.Ultimo?.Cobertura);
        Assert.Null(_consulta.Ultimo?.Paciente);
        Assert.Equal(1, _consulta.Ultimo?.PageIndex);
        Assert.Equal(Paginacion.TamanoMaximo, _consulta.Ultimo?.PageSize);
    }

    [Fact]
    public async Task Buscar_CuandoEsPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Paciente(10)).BuscarAsync(Filtro()));
    }

    [Fact]
    public async Task Detalle_CuandoElTurnoEsDeOtroOdontologo_EntoncesLanzaAccesoDenegado()
    {
        _consulta.Detalle = Detalle(odontologoId: 3);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => Crear(FakeUsuarioActual.Odontologo(7)).ObtenerDetalleAsync(1));
        Assert.NotNull(await Crear(FakeUsuarioActual.Secretaria()).ObtenerDetalleAsync(1));
    }

    [Fact]
    public async Task Detalle_CuandoNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => Crear(FakeUsuarioActual.Secretaria()).ObtenerDetalleAsync(1));
    }

    private static TurnoDetalleAdministrativoDto Detalle(int odontologoId) => new(
        new TurnoHistorialDto(1, Desde, "09:00", "09:30", TipoTurno.Programado, EstadoTurno.Finalizado, 10, "Pérez, Juan",
            "30111222", odontologoId, "Díaz, Carolina", null, true, false, null, 0, 0),
        [], []);

    private sealed class FakeConsultaHistorial : IConsultaHistorialTurnos
    {
        public FiltroHistorialTurnosDto? Ultimo { get; private set; }
        public TurnoDetalleAdministrativoDto? Detalle { get; set; }

        public Task<ResultadoPaginado<TurnoHistorialDto>> BuscarAsync(FiltroHistorialTurnosDto filtro, CancellationToken ct = default)
        {
            Ultimo = filtro;
            return Task.FromResult(new ResultadoPaginado<TurnoHistorialDto>([], 0, filtro.PageIndex, filtro.PageSize));
        }

        public Task<TurnoDetalleAdministrativoDto?> ObtenerDetalleAsync(int turnoId, CancellationToken ct = default) =>
            Task.FromResult(Detalle);
    }
}
