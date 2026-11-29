using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Tests.Identidad;

public class BusquedaPacientesTests
{
    // ---------- Paginación ----------

    [Theory]
    [InlineData(1, 10, 1, 10)]
    [InlineData(0, 10, 1, 10)]
    [InlineData(-3, 0, 1, 10)]
    [InlineData(2, -5, 2, 10)]
    [InlineData(3, 50, 3, 50)]
    [InlineData(1, 500, 1, 50)]
    public void Normalizar_CuandoRecibePaginaYTamano_EntoncesLosAcotaALosLimites(
        int pagina, int tamano, int paginaEsperada, int tamanoEsperado)
    {
        var (pageIndex, pageSize) = Paginacion.Normalizar(pagina, tamano);

        Assert.Equal(paginaEsperada, pageIndex);
        Assert.Equal(tamanoEsperado, pageSize);
    }

    // ---------- Criterio de búsqueda ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_CuandoElFiltroEstaVacio_EntoncesNoFiltra(string? filtro)
    {
        var criterio = CriterioBusquedaPaciente.Crear(filtro);

        Assert.True(criterio.EstaVacio);
        Assert.Empty(criterio.Palabras);
        Assert.Null(criterio.Digitos);
    }

    [Fact]
    public void Crear_CuandoEsApellidoYNombre_EntoncesSeparaLasPalabrasEnMinusculas()
    {
        var criterio = CriterioBusquedaPaciente.Crear("  Pérez   JUAN ");

        Assert.Equal(new[] { "pérez", "juan" }, criterio.Palabras);
        Assert.Null(criterio.Digitos);
    }

    [Fact]
    public void Crear_CuandoEsUnDniConPuntos_EntoncesQuedanSoloLosDigitos()
    {
        var criterio = CriterioBusquedaPaciente.Crear("30.111.222");

        Assert.Empty(criterio.Palabras);
        Assert.Equal("30111222", criterio.Digitos);
    }

    [Fact]
    public void Crear_CuandoEsUnTelefonoConGuionesYEspacios_EntoncesQuedanSoloLosDigitos()
    {
        var criterio = CriterioBusquedaPaciente.Crear("381 555-4444");

        Assert.Equal("3815554444", criterio.Digitos);
        Assert.Empty(criterio.Palabras);
    }

    [Fact]
    public void Crear_CuandoMezclaApellidoYNumero_EntoncesConservaAmbos()
    {
        var criterio = CriterioBusquedaPaciente.Crear("Gómez 3811");

        Assert.Equal(new[] { "gómez" }, criterio.Palabras);
        Assert.Equal("3811", criterio.Digitos);
    }

    [Fact]
    public void Crear_CuandoElFiltroEsMuyLargo_EntoncesLoRecortaParaNoArmarConsultasEnormes()
    {
        var criterio = CriterioBusquedaPaciente.Crear(string.Join(' ', Enumerable.Repeat("ana", 50)));

        Assert.True(criterio.Palabras.Count <= CriterioBusquedaPaciente.MaximoPalabras);
    }
}
