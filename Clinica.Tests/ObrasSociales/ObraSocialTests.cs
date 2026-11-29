using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Tests.ObrasSociales;

public class ObraSocialTests
{
    [Fact]
    public void Constructor_CuandoLosDatosSonValidos_EntoncesNormalizaElCodigoEnMayusculas()
    {
        var os = new ObraSocial(" osde ", "OSDE", ModalidadPresentacion.PortalWeb, 80m, "https://portal.osde.test");

        Assert.Equal("OSDE", os.Codigo);
        Assert.Equal(ModalidadPresentacion.PortalWeb, os.Modalidad);
        Assert.Equal(80m, os.PorcentajeCobertura);
        Assert.True(os.Activo);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100.01)]
    public void Constructor_CuandoElPorcentajeEstaFueraDeRango_EntoncesLanzaDomainException(double porcentaje)
    {
        Assert.Throws<DomainException>(() =>
            new ObraSocial("GAL", "Galeno", ModalidadPresentacion.PlanillaCirculo, (decimal)porcentaje));
    }

    [Fact]
    public void Constructor_CuandoLaModalidadNoExiste_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => new ObraSocial("GAL", "Galeno", (ModalidadPresentacion)99, 50m));
    }

    [Fact]
    public void Constructor_CuandoElCodigoSuperaElLargo_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => new ObraSocial(
            new string('A', ObraSocial.LongitudMaximaCodigo + 1), "Galeno", ModalidadPresentacion.PlanillaCirculo, 50m));
    }

    [Fact]
    public void CalcularMontoCubierto_CuandoHayCobertura_EntoncesRedondeaADosDecimales()
    {
        var os = new ObraSocial("SAN", "Sancor", ModalidadPresentacion.PortalWeb, 33.33m);

        Assert.Equal(3333.33m, os.CalcularMontoCubierto(10001m));
    }

    [Fact]
    public void Actualizar_CuandoCambiaLaModalidad_EntoncesConservaElCodigo()
    {
        var os = new ObraSocial("GAL", "Galeno", ModalidadPresentacion.PlanillaCirculo, 60m);

        os.Actualizar("Galeno Argentina", ModalidadPresentacion.PortalWeb, 65m, null);

        Assert.Equal("GAL", os.Codigo);
        Assert.Equal("Galeno Argentina", os.Nombre);
        Assert.Equal(ModalidadPresentacion.PortalWeb, os.Modalidad);
        Assert.Equal(65m, os.PorcentajeCobertura);
    }
}
