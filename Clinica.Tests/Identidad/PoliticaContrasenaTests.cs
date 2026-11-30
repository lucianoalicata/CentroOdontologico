using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Tests.Identidad;

public class PoliticaContrasenaTests
{
    [Theory]
    [InlineData("clave123")]
    [InlineData("Una clave larga 2026")]
    public void Validar_CuandoTieneOchoCaracteresConLetrasYNumeros_EntoncesLaAcepta(string password)
    {
        Assert.Equal(password, PoliticaContrasena.Validar(password));
    }

    [Theory]
    [InlineData(null, "al menos 8")]
    [InlineData("abc12", "al menos 8")]
    [InlineData("abcdefghij", "letras y números")]
    [InlineData("12345678", "letras y números")]
    public void Validar_CuandoNoCumple_EntoncesLanzaDomainExceptionConElMotivo(string? password, string motivo)
    {
        var ex = Assert.Throws<DomainException>(() => PoliticaContrasena.Validar(password));
        Assert.Contains(motivo, ex.Message);
    }

    [Fact]
    public void Validar_CuandoSuperaElMaximo_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => PoliticaContrasena.Validar(new string('a', 100) + "1"));
    }
}
