using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Odontograma.Servicios;
using Clinica.Infraestructura.Odontograma.Datos;

namespace Clinica.Tests.Odontograma;

public class CatalogoCondicionesTests
{
    [Fact]
    public async Task ListarCondiciones_CuandoLoConsultaElOdontologo_EntoncesDevuelveSoloLasActivasOrdenadasPorNombre()
    {
        var repo = new FakeOdontogramas();
        repo.SembrarCondicion("SEL", "Sellante");
        repo.SembrarCondicion("CAR", "Caries");
        repo.SembrarCondicion("VIE", "Condición vieja", activa: false);
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Odontologo" }, OdontologoId = 1 };

        var resultado = await new ListarCondicionesDentalesUseCase(repo, usuario).EjecutarAsync();

        Assert.Equal(new[] { "CAR", "SEL" }, resultado.Select(c => c.Codigo));
    }

    [Fact]
    public async Task ListarCondiciones_CuandoLoConsultaUnPaciente_EntoncesLanzaAccesoDenegado()
    {
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Paciente" } };

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            new ListarCondicionesDentalesUseCase(new FakeOdontogramas(), usuario).EjecutarAsync());
    }

    [Fact]
    public void Seeder_CuandoElCatalogoEstaVacio_EntoncesAgregaTodasLasCondicionesConCodigosUnicos()
    {
        var faltantes = CondicionesDentalesSeeder.Faltantes(Array.Empty<string>());

        Assert.Equal(CondicionesDentalesSeeder.Condiciones().Count, faltantes.Count);
        Assert.Equal(faltantes.Count, faltantes.Select(c => c.Codigo).Distinct().Count());
    }

    [Fact]
    public void Seeder_CuandoYaExistenAlgunasCondiciones_EntoncesAgregaSoloLasQueFaltan()
    {
        var faltantes = CondicionesDentalesSeeder.Faltantes(new[] { "CAR", "obt" });

        Assert.DoesNotContain(faltantes, c => c.Codigo is "CAR" or "OBT");
        Assert.Equal(CondicionesDentalesSeeder.Condiciones().Count - 2, faltantes.Count);
    }
}
