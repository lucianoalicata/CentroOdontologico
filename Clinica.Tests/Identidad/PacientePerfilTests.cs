using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Tests.Identidad;

public class PacientePerfilTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private static PacientePerfil Crear(DateOnly nacimiento, string dni = "30111222") =>
        new("Juan", "Pérez", dni, "3811111111", nacimiento, Hoy);

    [Fact]
    public void Crear_CuandoNacioHoy_EntoncesEsValido()
    {
        Assert.Equal(Hoy, Crear(Hoy).FechaNacimiento);
    }

    [Fact]
    public void Crear_CuandoLaFechaEsFutura_EntoncesLanzaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => Crear(Hoy.AddDays(1)));
        Assert.Equal("La fecha de nacimiento no puede ser futura.", ex.Message);
    }

    [Fact]
    public void Crear_CuandoTendriaMasDeLaEdadMaxima_EntoncesLanzaDomainException()
    {
        var limite = Hoy.AddYears(-PacientePerfil.EdadMaximaAnios);

        Assert.Equal(limite, Crear(limite).FechaNacimiento);
        var ex = Assert.Throws<DomainException>(() => Crear(limite.AddDays(-1)));
        Assert.Contains("más de 120 años", ex.Message);
    }

    [Theory]
    [InlineData("30.111.222", "30111222")]
    [InlineData(" 1234567 ", "1234567")]
    public void Crear_CuandoElDniTienePuntosOEspacios_EntoncesLoNormaliza(string dni, string esperado)
    {
        Assert.Equal(esperado, Crear(new DateOnly(1990, 1, 1), dni).Dni);
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("123456789")]
    [InlineData("30A11222")]
    public void Crear_CuandoElDniNoTiene7u8Digitos_EntoncesLanzaDomainException(string dni)
    {
        Assert.Throws<DomainException>(() => Crear(new DateOnly(1990, 1, 1), dni));
    }

    [Fact]
    public void ActualizarDatos_CuandoLaFechaEsInvalida_EntoncesNoModificaNingunDato()
    {
        var paciente = Crear(new DateOnly(1990, 1, 1));

        Assert.Throws<DomainException>(() =>
            paciente.ActualizarDatos("Otro", "Nombre", "3819999999", Hoy.AddDays(1), Hoy, "Calle 1"));

        Assert.Equal("Juan", paciente.Nombre);
        Assert.Equal(new DateOnly(1990, 1, 1), paciente.FechaNacimiento);
        Assert.Null(paciente.Domicilio);
    }

    [Fact]
    public void ActualizarTelefono_CuandoEsValido_EntoncesSoloCambiaElTelefono()
    {
        var paciente = Crear(new DateOnly(1990, 5, 14));

        paciente.ActualizarTelefono("  3815555555 ");

        Assert.Equal("3815555555", paciente.Telefono);
        Assert.Equal("Juan", paciente.Nombre);
    }

    [Fact]
    public void ActualizarTelefono_CuandoEstaVacio_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => Crear(new DateOnly(1990, 5, 14)).ActualizarTelefono(" "));
    }
}
