using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.ObrasSociales;

public class PresentacionServiceTests
{
    private readonly FakeObrasSociales _obrasSociales = new();
    private readonly FakePresentaciones _presentaciones = new();
    private readonly FakeConsultaCargosCubiertos _cargos = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 12, 5, 10, 0, 0));
    private readonly FakeUnitOfWork _uow = new();
    private readonly ObraSocial _galeno;
    private readonly ObraSocial _osde;

    public PresentacionServiceTests()
    {
        _galeno = _obrasSociales.Sembrar(new ObraSocial("GALENO", "Galeno", ModalidadPresentacion.PlanillaCirculo, 60m));
        _osde = _obrasSociales.Sembrar(new ObraSocial("OSDE", "OSDE", ModalidadPresentacion.PortalWeb, 80m));
        _cargos.Cargos.Add(new CargoCubiertoDto(1, 10, "Pérez, Juan", "61234561", new DateOnly(2026, 11, 20), 600.01m,
        [
            new LineaCargoCubiertoDto(11, "02.01", "Obturación simple", 1, 16, 500m),
            new LineaCargoCubiertoDto(12, "08.01", "Radiografía periapical", 1, 16, 500.02m),
        ]));
    }

    private PresentacionService Crear() => new(_presentaciones, _obrasSociales, _cargos, _reloj, _uow);

    [Fact]
    public async Task Armar_CuandoHayCargosCubiertosDelMes_EntoncesCreaLaPresentacionConUnaLineaPorPrestacion()
    {
        var presentacion = await Crear().ArmarAsync(new ArmarPresentacionDto(_galeno.Id, 2026, 11));

        Assert.Equal((_galeno.Id, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)), _cargos.UltimaConsulta);
        Assert.Equal(ModalidadPresentacion.PlanillaCirculo, presentacion.Modalidad);
        Assert.Equal(2, presentacion.Items.Count);
        Assert.Equal(600.01m, presentacion.TotalPresentado);
        Assert.Equal("Galeno", presentacion.ObraSocialNombre);
    }

    [Fact]
    public async Task Armar_CuandoYaExisteAbierta_EntoncesLaActualizaSinDuplicar()
    {
        await Crear().ArmarAsync(new ArmarPresentacionDto(_galeno.Id, 2026, 11));

        var otra = await Crear().ArmarAsync(new ArmarPresentacionDto(_galeno.Id, 2026, 11));

        Assert.Single(_presentaciones.Lista);
        Assert.Equal(2, otra.Items.Count);
    }

    [Fact]
    public async Task Armar_CuandoElPeriodoEsFuturo_EntoncesLanzaDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() => Crear().ArmarAsync(new ArmarPresentacionDto(_galeno.Id, 2027, 1)));
    }

    [Fact]
    public async Task Armar_CuandoYaFuePresentada_EntoncesLanzaDomainException()
    {
        var armada = await Crear().ArmarAsync(new ArmarPresentacionDto(_galeno.Id, 2026, 11));
        await Crear().PresentarAsync(armada.Id);

        await Assert.ThrowsAsync<DomainException>(() => Crear().ArmarAsync(new ArmarPresentacionDto(_galeno.Id, 2026, 11)));
    }

    [Fact]
    public async Task Armar_CuandoLaObraSocialNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => Crear().ArmarAsync(new ArmarPresentacionDto(99, 2026, 11)));
    }

    [Fact]
    public async Task CircuitoPortal_CuandoSeCarganTodasYSeRegistranLosResultados_EntoncesQuedaCerrada()
    {
        var servicio = Crear();
        var armada = await servicio.ArmarAsync(new ArmarPresentacionDto(_osde.Id, 2026, 11));

        await servicio.MarcarCargadoEnPortalAsync(armada.Id, 11, new MarcarCargadoEnPortalDto("AUT-1"));
        await servicio.MarcarCargadoEnPortalAsync(armada.Id, 12, new MarcarCargadoEnPortalDto("AUT-2"));
        var presentada = await servicio.PresentarAsync(armada.Id);
        Assert.Equal(new DateOnly(2026, 12, 5), presentada.FechaPresentacion);

        await servicio.RegistrarResultadoAsync(armada.Id, 11, new RegistrarResultadoItemDto(true, null));
        var cerrada = await servicio.RegistrarResultadoAsync(armada.Id, 12, new RegistrarResultadoItemDto(false, "Pieza no cubierta"));

        Assert.Equal(EstadoPresentacion.Cerrada, cerrada.Estado);
        Assert.Equal(0, cerrada.Pendientes);
        Assert.Equal(cerrada.TotalPresentado, cerrada.TotalAceptado + cerrada.TotalRechazado);
    }
}
