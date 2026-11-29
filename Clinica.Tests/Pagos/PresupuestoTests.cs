using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;

namespace Clinica.Tests.Pagos;

public class PresupuestoTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private static Presupuesto Nuevo() => new(10, 1, Hoy,
    [
        new ItemPresupuesto("03.01", "Tratamiento de conducto", 75000m, 1, 16),
        new ItemPresupuesto("04.05", "Corona", 220000m, 1, 16),
    ], "Plan de rehabilitación");

    [Fact]
    public void Constructor_CuandoLosDatosSonValidos_EntoncesQuedaPendienteYVenceALos30Dias()
    {
        var presupuesto = Nuevo();

        Assert.Equal(EstadoPresupuesto.Pendiente, presupuesto.Estado);
        Assert.Equal(295000m, presupuesto.Total);
        Assert.Equal(Hoy.AddDays(Presupuesto.DiasDeValidez), presupuesto.Vencimiento);
    }

    [Fact]
    public void Constructor_CuandoNoTieneItems_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => new Presupuesto(10, 1, Hoy, [], null));
    }

    [Fact]
    public void Aceptar_CuandoEstaVigente_EntoncesQuedaAceptado()
    {
        var presupuesto = Nuevo();

        presupuesto.Aceptar(Hoy.AddDays(10));

        Assert.Equal(EstadoPresupuesto.Aceptado, presupuesto.Estado);
    }

    [Fact]
    public void Aceptar_CuandoEstaVencido_EntoncesLanzaDomainException()
    {
        var presupuesto = Nuevo();

        Assert.Throws<DomainException>(() => presupuesto.Aceptar(presupuesto.Vencimiento.AddDays(1)));
        Assert.Equal(EstadoPresupuesto.Pendiente, presupuesto.Estado);
    }

    [Fact]
    public void Aceptar_CuandoYaFueRechazado_EntoncesLanzaDomainException()
    {
        var presupuesto = Nuevo();
        presupuesto.Rechazar();

        Assert.Throws<DomainException>(() => presupuesto.Aceptar(Hoy));
    }

    [Fact]
    public void ItemsParaCargo_CuandoSeAcepta_EntoncesCopiaLosItemsConSusPrecios()
    {
        var items = Nuevo().ItemsParaCargo();

        Assert.Equal(2, items.Count);
        Assert.Equal(295000m, items.Sum(i => i.Subtotal));
        Assert.Equal("03.01", items[0].Codigo);
    }
}
