using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Tests.ObrasSociales;

public class AfiliacionTests
{
    private static readonly DateTime Ahora = new(2026, 11, 30, 13, 0, 0, DateTimeKind.Utc);

    private static Afiliacion Nueva(string numero = "  123456789 ") => new(10, 2, numero, " 210 ");

    [Fact]
    public void Constructor_CuandoLosDatosSonValidos_EntoncesQuedaSinVerificar()
    {
        var afiliacion = Nueva();

        Assert.Equal("123456789", afiliacion.NumeroAfiliado);
        Assert.Equal("210", afiliacion.Plan);
        Assert.Equal(EstadoVerificacion.SinVerificar, afiliacion.EstadoVerificacion);
        Assert.False(afiliacion.PuedeFacturarse);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_CuandoFaltaElNumeroDeAfiliado_EntoncesLanzaDomainException(string numero)
    {
        Assert.Throws<DomainException>(() => Nueva(numero));
    }

    [Fact]
    public void RegistrarVerificacion_CuandoLaObraSocialLaInformaActiva_EntoncesPuedeFacturarse()
    {
        var afiliacion = Nueva();

        afiliacion.RegistrarVerificacion(EstadoVerificacion.Activa, Ahora, "Afiliado al día");

        Assert.True(afiliacion.PuedeFacturarse);
        Assert.Equal(Ahora, afiliacion.FechaVerificacion);
        Assert.Equal("Afiliado al día", afiliacion.DetalleVerificacion);
    }

    [Fact]
    public void RegistrarVerificacion_CuandoQuedaSuspendida_EntoncesNoPuedeFacturarse()
    {
        var afiliacion = Nueva();
        afiliacion.RegistrarVerificacion(EstadoVerificacion.Activa, Ahora, null);

        afiliacion.RegistrarVerificacion(EstadoVerificacion.Suspendida, Ahora.AddDays(1), "Deuda de cuota");

        Assert.False(afiliacion.PuedeFacturarse);
    }

    [Fact]
    public void RegistrarVerificacion_CuandoElResultadoEsSinVerificar_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Nueva().RegistrarVerificacion(EstadoVerificacion.SinVerificar, Ahora, null));
    }

    [Fact]
    public void Actualizar_CuandoCambiaElNumero_EntoncesVuelveASinVerificar()
    {
        var afiliacion = Nueva();
        afiliacion.RegistrarVerificacion(EstadoVerificacion.Activa, Ahora, null);

        afiliacion.Actualizar("987654321", "310");

        Assert.Equal(EstadoVerificacion.SinVerificar, afiliacion.EstadoVerificacion);
        Assert.Null(afiliacion.FechaVerificacion);
    }

    [Fact]
    public void Actualizar_CuandoSoloCambiaElPlan_EntoncesConservaLaVerificacion()
    {
        var afiliacion = Nueva();
        afiliacion.RegistrarVerificacion(EstadoVerificacion.Activa, Ahora, null);

        afiliacion.Actualizar("123456789", "410");

        Assert.Equal(EstadoVerificacion.Activa, afiliacion.EstadoVerificacion);
        Assert.Equal("410", afiliacion.Plan);
    }

    [Fact]
    public void PuedeFacturarse_CuandoEstaDadaDeBaja_EntoncesDevuelveFalse()
    {
        var afiliacion = Nueva();
        afiliacion.RegistrarVerificacion(EstadoVerificacion.Activa, Ahora, null);

        afiliacion.Desactivar();

        Assert.False(afiliacion.PuedeFacturarse);
    }

    [Fact]
    public void Reincorporar_CuandoVuelveConElMismoNumero_EntoncesQuedaActivaPeroSinVerificar()
    {
        var afiliacion = Nueva();
        afiliacion.RegistrarVerificacion(EstadoVerificacion.Activa, Ahora, null);
        afiliacion.Desactivar();

        afiliacion.Reincorporar("123456789", null);

        Assert.True(afiliacion.Activo);
        Assert.Equal(EstadoVerificacion.SinVerificar, afiliacion.EstadoVerificacion);
        Assert.Null(afiliacion.Plan);
    }
}
