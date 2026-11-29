using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Tests.ObrasSociales;

public class PresentacionTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 5);

    private static ItemPresentacion Item(int itemCargoId, decimal monto = 1000m) =>
        new(itemCargoId, cargoId: 1, pacienteId: 10, "Pérez, Juan", "61234561", new DateOnly(2026, 11, 20),
            "02.01", "Obturación simple", 1, 16, monto);

    private static Presentacion Planilla() => new(1, ModalidadPresentacion.PlanillaCirculo, 2026, 11);
    private static Presentacion Portal() => new(2, ModalidadPresentacion.PortalWeb, 2026, 11);

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Constructor_CuandoElMesEsInvalido_EntoncesLanzaDomainException(int mes)
    {
        Assert.Throws<DomainException>(() => new Presentacion(1, ModalidadPresentacion.PlanillaCirculo, 2026, mes));
    }

    [Fact]
    public void AgregarItems_CuandoUnaLineaYaEstaEnLaPresentacion_EntoncesNoLaDuplica()
    {
        var presentacion = Planilla();

        presentacion.AgregarItems([Item(1), Item(2)]);
        presentacion.AgregarItems([Item(2), Item(3)]);

        Assert.Equal(new[] { 1, 2, 3 }, presentacion.Items.Select(i => i.ItemCargoId));
        Assert.Equal(3000m, presentacion.TotalPresentado);
    }

    [Fact]
    public void Presentar_CuandoEsPlanillaConItems_EntoncesQuedaPresentadaConLaFecha()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1)]);

        presentacion.Presentar(Hoy);

        Assert.Equal(EstadoPresentacion.Presentada, presentacion.Estado);
        Assert.Equal(Hoy, presentacion.FechaPresentacion);
    }

    [Fact]
    public void Presentar_CuandoNoTieneItems_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => Planilla().Presentar(Hoy));
    }

    [Fact]
    public void Presentar_CuandoEsPortalYFaltaCargarItems_EntoncesLanzaDomainException()
    {
        var presentacion = Portal();
        presentacion.AgregarItems([Item(1), Item(2)]);
        presentacion.MarcarCargadoEnPortal(1, "AUT-001");

        var ex = Assert.Throws<DomainException>(() => presentacion.Presentar(Hoy));
        Assert.Contains("portal", ex.Message);
    }

    [Fact]
    public void MarcarCargadoEnPortal_CuandoLaObraSocialPresentaEnPlanilla_EntoncesLanzaDomainException()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1)]);

        Assert.Throws<DomainException>(() => presentacion.MarcarCargadoEnPortal(1, "AUT-001"));
    }

    [Fact]
    public void MarcarCargadoEnPortal_CuandoSeCarganTodos_EntoncesSePuedePresentar()
    {
        var presentacion = Portal();
        presentacion.AgregarItems([Item(1), Item(2)]);

        presentacion.MarcarCargadoEnPortal(1, " AUT-001 ");
        presentacion.MarcarCargadoEnPortal(2, "AUT-002");
        presentacion.Presentar(Hoy);

        Assert.Equal("AUT-001", presentacion.Items.First().CodigoAutorizacion);
        Assert.Equal(EstadoPresentacion.Presentada, presentacion.Estado);
    }

    [Fact]
    public void AgregarItems_CuandoYaFuePresentada_EntoncesLanzaDomainException()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1)]);
        presentacion.Presentar(Hoy);

        Assert.Throws<DomainException>(() => presentacion.AgregarItems([Item(2)]));
    }

    [Fact]
    public void RegistrarResultado_CuandoTodavíaNoSePresento_EntoncesLanzaDomainException()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1)]);

        Assert.Throws<DomainException>(() => presentacion.RegistrarResultado(1, aceptado: true, null));
    }

    [Fact]
    public void RegistrarResultado_CuandoSeRechazaSinMotivo_EntoncesLanzaDomainException()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1)]);
        presentacion.Presentar(Hoy);

        Assert.Throws<DomainException>(() => presentacion.RegistrarResultado(1, aceptado: false, " "));
    }

    [Fact]
    public void RegistrarResultado_CuandoSeResuelvenTodos_EntoncesSeCierraConLosTotales()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1, 1000m), Item(2, 500m)]);
        presentacion.Presentar(Hoy);

        presentacion.RegistrarResultado(1, aceptado: true, null);
        Assert.Equal(EstadoPresentacion.Presentada, presentacion.Estado);
        presentacion.RegistrarResultado(2, aceptado: false, "Falta firma del afiliado");

        Assert.Equal(EstadoPresentacion.Cerrada, presentacion.Estado);
        Assert.Equal(1000m, presentacion.TotalAceptado);
        Assert.Equal(500m, presentacion.TotalRechazado);
        Assert.Equal("Falta firma del afiliado", presentacion.Items.Last().MotivoRechazo);
    }

    [Fact]
    public void RegistrarResultado_CuandoElItemNoEsDeLaPresentacion_EntoncesLanzaDomainException()
    {
        var presentacion = Planilla();
        presentacion.AgregarItems([Item(1)]);
        presentacion.Presentar(Hoy);

        Assert.Throws<DomainException>(() => presentacion.RegistrarResultado(99, aceptado: true, null));
    }

    [Fact]
    public void RepartirMonto_CuandoHayRedondeo_EntoncesLasLineasSumanExactamenteLoCubierto()
    {
        var montos = Presentacion.RepartirMonto(1000.01m, [333.33m, 333.33m, 333.35m]);

        Assert.Equal(1000.01m, montos.Sum());
        Assert.Equal(3, montos.Count);
    }
}
