using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;

namespace Clinica.Tests.Pagos;

public class CargoTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);
    private static readonly DateTime AhoraUtc = new(2026, 11, 30, 13, 0, 0, DateTimeKind.Utc);

    private static ItemCargo Item(decimal precio = 10000m, int cantidad = 1) =>
        new("02.01", "Obturación simple", precio, cantidad, 16);

    private static Cargo Particular(params ItemCargo[] items) =>
        new(10, Hoy, "Atención", OrigenCargo.Atencion, items.Length == 0 ? [Item()] : items);

    private static Cargo ConCobertura(decimal porcentaje, params ItemCargo[] items) =>
        new(10, Hoy, "Atención", OrigenCargo.Atencion, items.Length == 0 ? [Item()] : items,
            new CoberturaCargo(3, "61234561", porcentaje));

    // ---------- Importes ----------

    [Fact]
    public void Constructor_CuandoEsParticular_EntoncesElPacientePagaElTotal()
    {
        var cargo = Particular(Item(10000m, 2), Item(5000m));

        Assert.Equal(25000m, cargo.Total);
        Assert.Equal(0m, cargo.MontoObraSocial);
        Assert.Equal(25000m, cargo.MontoPaciente);
        Assert.Equal(25000m, cargo.Saldo);
        Assert.False(cargo.TieneCobertura);
    }

    [Fact]
    public void Constructor_CuandoTieneCobertura_EntoncesSeparaLaParteDeLaObraSocialYLaDelPaciente()
    {
        var cargo = ConCobertura(70m, Item(10001m));

        Assert.Equal(7000.70m, cargo.MontoObraSocial);
        Assert.Equal(3000.30m, cargo.MontoPaciente);
        Assert.Equal(cargo.Total, cargo.MontoObraSocial + cargo.MontoPaciente);
        Assert.Equal("61234561", cargo.NumeroAfiliado);
    }

    [Fact]
    public void Constructor_CuandoNoTieneItems_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => new Cargo(10, Hoy, "Atención", OrigenCargo.Manual, []));
    }

    [Fact]
    public void Constructor_CuandoElPorcentajeEstaFueraDeRango_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => ConCobertura(120m));
    }

    [Fact]
    public void ItemCargo_CuandoLaCantidadNoEsPositiva_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => Item(cantidad: 0));
    }

    // ---------- Pagos ----------

    [Fact]
    public void RegistrarPago_CuandoEsParcial_EntoncesReduceElSaldo()
    {
        var cargo = Particular(Item(10000m));

        var pago = cargo.RegistrarPago(4000m, MedioPago.Efectivo, AhoraUtc, 50);

        Assert.Equal(6000m, cargo.Saldo);
        Assert.False(cargo.EstaSaldado);
        Assert.Equal(50, pago.RegistradoPor);
        Assert.Null(pago.NumeroCuota);
    }

    [Fact]
    public void RegistrarPago_CuandoCancelaElSaldo_EntoncesQuedaSaldado()
    {
        var cargo = ConCobertura(80m, Item(10000m));

        cargo.RegistrarPago(2000m, MedioPago.Debito, AhoraUtc, 50);

        Assert.True(cargo.EstaSaldado);
        Assert.Equal(0m, cargo.Saldo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10000.01)]
    public void RegistrarPago_CuandoElMontoEsInvalidoOSuperaElSaldo_EntoncesLanzaDomainException(double monto)
    {
        var cargo = Particular(Item(10000m));

        Assert.Throws<DomainException>(() => cargo.RegistrarPago((decimal)monto, MedioPago.Efectivo, AhoraUtc, 50));
        Assert.Empty(cargo.Pagos);
    }

    [Fact]
    public void RegistrarPago_CuandoElCargoEstaAnulado_EntoncesLanzaDomainException()
    {
        var cargo = Particular();
        cargo.Anular("Cargado por error", 50, AhoraUtc);

        Assert.Throws<DomainException>(() => cargo.RegistrarPago(100m, MedioPago.Efectivo, AhoraUtc, 50));
    }

    // ---------- Cuotas ----------

    [Fact]
    public void FinanciarEnCuotas_CuandoElImporteNoEsDivisible_EntoncesLaDiferenciaVaALaUltimaCuota()
    {
        var cargo = Particular(Item(10000m));

        cargo.FinanciarEnCuotas(3, new DateOnly(2026, 12, 10));

        var cuotas = cargo.Cuotas.OrderBy(c => c.Numero).ToList();
        Assert.Equal(new[] { 3333.33m, 3333.33m, 3333.34m }, cuotas.Select(c => c.Monto));
        Assert.Equal(new[] { new DateOnly(2026, 12, 10), new DateOnly(2027, 1, 10), new DateOnly(2027, 2, 10) },
            cuotas.Select(c => c.Vencimiento));
        Assert.Equal(cargo.MontoPaciente, cuotas.Sum(c => c.Monto));
    }

    [Fact]
    public void FinanciarEnCuotas_CuandoYaTienePagos_EntoncesLanzaDomainException()
    {
        var cargo = Particular(Item(10000m));
        cargo.RegistrarPago(1000m, MedioPago.Efectivo, AhoraUtc, 50);

        Assert.Throws<DomainException>(() => cargo.FinanciarEnCuotas(3, Hoy));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(25)]
    public void FinanciarEnCuotas_CuandoLaCantidadEstaFueraDeRango_EntoncesLanzaDomainException(int cantidad)
    {
        Assert.Throws<DomainException>(() => Particular().FinanciarEnCuotas(cantidad, Hoy));
    }

    [Fact]
    public void FinanciarEnCuotas_CuandoYaTienePlan_EntoncesLanzaDomainException()
    {
        var cargo = Particular();
        cargo.FinanciarEnCuotas(2, Hoy);

        Assert.Throws<DomainException>(() => cargo.FinanciarEnCuotas(3, Hoy));
    }

    [Fact]
    public void RegistrarPago_CuandoHayCuotas_EntoncesLasCancelaEnOrdenYReferenciaLaPrimeraImpaga()
    {
        var cargo = Particular(Item(9000m));
        cargo.FinanciarEnCuotas(3, Hoy);

        var primero = cargo.RegistrarPago(4500m, MedioPago.Transferencia, AhoraUtc, 50);
        var segundo = cargo.RegistrarPago(1500m, MedioPago.Efectivo, AhoraUtc, 50);

        Assert.Equal(1, primero.NumeroCuota);
        Assert.Equal(2, segundo.NumeroCuota);
        var estado = cargo.EstadoDeCuotas();
        Assert.Equal(new[] { 3000m, 3000m, 0m }, estado.Select(e => e.Pagado));
        Assert.Equal(new[] { true, true, false }, estado.Select(e => e.EstaPaga));
    }

    // ---------- Anulación ----------

    [Fact]
    public void Anular_CuandoNoTienePagos_EntoncesQuedaAnuladoConMotivoYAutorYSinSaldo()
    {
        var cargo = Particular();

        cargo.Anular("  Cargado por error  ", 50, AhoraUtc);

        Assert.True(cargo.Anulado);
        Assert.Equal("Cargado por error", cargo.MotivoAnulacion);
        Assert.Equal(50, cargo.AnuladoPor);
        Assert.Equal(0m, cargo.Saldo);
    }

    [Fact]
    public void Anular_CuandoTienePagos_EntoncesLanzaDomainException()
    {
        var cargo = Particular();
        cargo.RegistrarPago(100m, MedioPago.Efectivo, AhoraUtc, 50);

        Assert.Throws<DomainException>(() => cargo.Anular("Error", 50, AhoraUtc));
    }

    [Fact]
    public void Anular_CuandoFaltaElMotivo_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => Particular().Anular(" ", 50, AhoraUtc));
    }
}
