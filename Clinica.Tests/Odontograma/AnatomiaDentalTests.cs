using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Tests.Odontograma;

public class AnatomiaDentalTests
{
    [Theory]
    [InlineData(16, new[] { SuperficieDental.Vestibular, SuperficieDental.Palatina, SuperficieDental.Mesial, SuperficieDental.Distal, SuperficieDental.Oclusal })]
    [InlineData(11, new[] { SuperficieDental.Vestibular, SuperficieDental.Palatina, SuperficieDental.Mesial, SuperficieDental.Distal, SuperficieDental.Incisal })]
    [InlineData(43, new[] { SuperficieDental.Vestibular, SuperficieDental.Lingual, SuperficieDental.Mesial, SuperficieDental.Distal, SuperficieDental.Incisal })]
    [InlineData(36, new[] { SuperficieDental.Vestibular, SuperficieDental.Lingual, SuperficieDental.Mesial, SuperficieDental.Distal, SuperficieDental.Oclusal })]
    [InlineData(54, new[] { SuperficieDental.Vestibular, SuperficieDental.Palatina, SuperficieDental.Mesial, SuperficieDental.Distal, SuperficieDental.Oclusal })]
    [InlineData(72, new[] { SuperficieDental.Vestibular, SuperficieDental.Lingual, SuperficieDental.Mesial, SuperficieDental.Distal, SuperficieDental.Incisal })]
    public void SuperficiesDe_SegunLaPosicionDeLaPieza_EntoncesDevuelveSusCincoCaras(int codigoFdi, SuperficieDental[] esperadas)
    {
        Assert.Equal(esperadas, AnatomiaDental.SuperficiesDe(codigoFdi));
    }

    [Fact]
    public void ValidarSuperficie_CuandoEsPiezaCompleta_EntoncesDevuelveNull()
    {
        Assert.Null(AnatomiaDental.ValidarSuperficie(16, null));
    }

    [Fact]
    public void ValidarSuperficie_CuandoElValorNoEstaDefinido_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => AnatomiaDental.ValidarSuperficie(16, (SuperficieDental)99));
    }

    [Fact]
    public void ValidarSuperficie_CuandoNoCorresponde_EntoncesElMensajeIndicaLasValidas()
    {
        var ex = Assert.Throws<DomainException>(() => AnatomiaDental.ValidarSuperficie(21, SuperficieDental.Oclusal));

        Assert.Equal(
            "La pieza 21 no tiene superficie oclusal. Sus superficies son: vestibular, palatina, mesial, distal, incisal.",
            ex.Message);
    }

    [Fact]
    public void SuperficiesDe_CuandoLaPiezaNoEsValida_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => AnatomiaDental.SuperficiesDe(19));
    }
}
