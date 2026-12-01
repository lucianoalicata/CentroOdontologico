using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Configuracion;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Configuracion;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Configuracion;

public class DatosClinicaTests
{
    [Theory]
    [InlineData("20-12345678-6", "20-12345678-6")]
    [InlineData("20123456786", "20-12345678-6")]
    [InlineData(" 30-71234567-1 ", "30-71234567-1")]
    public void NormalizarCuit_CuandoElDigitoVerificadorEsCorrecto_EntoncesLoFormatea(string cuit, string esperado)
    {
        Assert.Equal(esperado, DatosClinica.NormalizarCuit(cuit));
    }

    [Theory]
    [InlineData("20-12345678-5")]
    [InlineData("2012345678")]
    [InlineData("20-1234567A-6")]
    public void NormalizarCuit_CuandoNoEsValido_EntoncesLanzaDomainException(string cuit)
    {
        Assert.Throws<DomainException>(() => DatosClinica.NormalizarCuit(cuit));
    }

    [Fact]
    public void Actualizar_CuandoElEmailEsInvalido_EntoncesNoModificaNada()
    {
        var datos = new DatosClinica("Clínica", "381", null, null, null);

        Assert.Throws<DomainException>(() => datos.Actualizar("Otra", "999", null, "sin-arroba", null));

        Assert.Equal("Clínica", datos.Nombre);
        Assert.Equal("381", datos.Telefono);
    }

    [Fact]
    public async Task Servicio_CuandoNoHayDatos_EntoncesDevuelveLosPredeterminadosYElAdministradorLosCrea()
    {
        var repo = new FakeRepo();
        var uow = new FakeUnitOfWork();

        var predeterminados = await new DatosClinicaService(repo, FakeUsuarioActual.Secretaria(), uow).ObtenerAsync();
        var guardados = await new DatosClinicaService(repo, FakeUsuarioActual.Administrador(), uow)
            .ActualizarAsync(new DatosClinicaDto("Clínica Sonrisa", "381 444-5555", "San Martín 100", "Info@Sonrisa.test", "20123456786"));

        Assert.Equal(DatosClinica.NombrePredeterminado, predeterminados.Nombre);
        Assert.Equal("info@sonrisa.test", guardados.Email);
        Assert.Equal("20-12345678-6", guardados.Cuit);
        Assert.NotNull(repo.Datos);
        Assert.Equal(1, uow.Guardados);
    }

    [Fact]
    public async Task Actualizar_CuandoNoEsAdministrador_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            new DatosClinicaService(new FakeRepo(), FakeUsuarioActual.Secretaria(), new FakeUnitOfWork())
                .ActualizarAsync(new DatosClinicaDto("X", null, null, null, null)));
    }

    private sealed class FakeRepo : IDatosClinicaRepository
    {
        public DatosClinica? Datos { get; private set; }
        public Task<DatosClinica?> ObtenerAsync(CancellationToken ct = default) => Task.FromResult(Datos);
        public Task AgregarAsync(DatosClinica datos, CancellationToken ct = default)
        {
            Datos = datos;
            return Task.CompletedTask;
        }
    }
}
