using Clinica.Dominio.ObrasSociales;
using Clinica.Infraestructura.ObrasSociales.Servicios;

namespace Clinica.Tests.ObrasSociales;

public class VerificadorAfiliacionSimuladoTests
{
    [Theory]
    [InlineData("12345", EstadoVerificacion.Inexistente)]
    [InlineData("1234567890123456", EstadoVerificacion.Inexistente)]
    [InlineData("61-234567-0", EstadoVerificacion.Suspendida)]
    [InlineData("612345671", EstadoVerificacion.Activa)]
    [InlineData("61 2345 6789", EstadoVerificacion.Activa)]
    public async Task Verificar_CuandoRecibeUnNumero_EntoncesDevuelveElResultadoDocumentado(
        string numero, EstadoVerificacion esperado)
    {
        var resultado = await new VerificadorAfiliacionSimulado().VerificarAsync("OSDE", numero);

        Assert.Equal(esperado, resultado.Estado);
        Assert.Contains("OSDE", resultado.Detalle);
    }
}
