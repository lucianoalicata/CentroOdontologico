using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Clinica.Tests.Identidad;

/// <summary>
/// Los textos de Identidad se validan en el dominio con los mismos largos que las columnas
/// de EF Core: un texto largo debe responder 400 (DomainException) y no 500 al guardar.
/// </summary>
public class LongitudesIdentidadTests
{
    private static readonly DateOnly Nacimiento = new(1990, 5, 10);
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private static string Texto(int largo) => new('a', largo);

    private static PacientePerfil Paciente(
        string? nombre = null, string? apellido = null, string? telefono = null, string? domicilio = null) =>
        new(nombre ?? "Juan", apellido ?? "Pérez", "30111222", telefono ?? "3811111111", Nacimiento, Hoy, domicilio);

    // ---------- Guard ----------

    [Fact]
    public void LargoMaximo_CuandoElTextoSuperaElLimite_EntoncesLanzaDomainExceptionConElCampo()
    {
        var ex = Assert.Throws<DomainException>(() => Guard.LargoMaximo("abcd", 3, "Nombre"));

        Assert.Contains("Nombre", ex.Message);
        Assert.Contains("3", ex.Message);
    }

    [Fact]
    public void LargoMaximo_CuandoElTextoEstaEnElLimite_EntoncesLoDevuelve()
    {
        Assert.Equal("abc", Guard.LargoMaximo("abc", 3, "Nombre"));
    }

    // ---------- Paciente ----------

    [Fact]
    public void Paciente_CuandoLosTextosEstanEnElLimite_EntoncesEsValido()
    {
        var paciente = Paciente(
            Texto(PacientePerfil.LongitudMaximaNombre),
            Texto(PacientePerfil.LongitudMaximaApellido),
            Texto(PacientePerfil.LongitudMaximaTelefono),
            Texto(PacientePerfil.LongitudMaximaDomicilio));

        Assert.Equal(PacientePerfil.LongitudMaximaDomicilio, paciente.Domicilio!.Length);
    }

    [Theory]
    [InlineData("nombre")]
    [InlineData("apellido")]
    [InlineData("telefono")]
    [InlineData("domicilio")]
    public void Paciente_CuandoUnTextoSuperaElLimite_EntoncesLanzaDomainException(string campo)
    {
        Assert.Throws<DomainException>(() => campo switch
        {
            "nombre" => Paciente(nombre: Texto(PacientePerfil.LongitudMaximaNombre + 1)),
            "apellido" => Paciente(apellido: Texto(PacientePerfil.LongitudMaximaApellido + 1)),
            "telefono" => Paciente(telefono: Texto(PacientePerfil.LongitudMaximaTelefono + 1)),
            _ => Paciente(domicilio: Texto(PacientePerfil.LongitudMaximaDomicilio + 1)),
        });
    }

    [Fact]
    public void ActualizarDatos_CuandoElDomicilioSuperaElLimite_EntoncesLanzaDomainExceptionYNoCambia()
    {
        var paciente = Paciente(domicilio: "San Martín 100");

        Assert.Throws<DomainException>(() => paciente.ActualizarDatos(
            "Juan", "Pérez", "3811111111", Nacimiento, Hoy, Texto(PacientePerfil.LongitudMaximaDomicilio + 1)));
        Assert.Equal("San Martín 100", paciente.Domicilio);
    }

    // ---------- Usuario y perfiles ----------

    [Fact]
    public void Usuario_CuandoElNombreSuperaElLimite_EntoncesLanzaDomainException()
    {
        Assert.Throws<DomainException>(() => new Usuario(
            Texto(Usuario.LongitudMaximaNombre + 1), "Pérez", "ana@clinica.test", "hash", RolUsuario.Secretaria));
    }

    [Fact]
    public void Usuario_CuandoElEmailSuperaElLimite_EntoncesLanzaDomainException()
    {
        var email = Texto(Usuario.LongitudMaximaEmail) + "@clinica.test";

        Assert.Throws<DomainException>(() => new Usuario("Ana", "Pérez", email, "hash", RolUsuario.Secretaria));
    }

    [Fact]
    public void Perfiles_CuandoMatriculaEspecialidadOLegajoSuperanElLimite_EntoncesLanzanDomainException()
    {
        Assert.Throws<DomainException>(() => new OdontologoPerfil(1, Texto(OdontologoPerfil.LongitudMaximaMatricula + 1), "General"));
        Assert.Throws<DomainException>(() => new OdontologoPerfil(1, "M-1", Texto(OdontologoPerfil.LongitudMaximaEspecialidad + 1)));
        Assert.Throws<DomainException>(() => new SecretariaPerfil(1, Texto(SecretariaPerfil.LongitudMaximaLegajo + 1)));
    }

    // ---------- Alineación con EF Core ----------

    private static readonly IModel Modelo = CrearModelo();

    private static IModel CrearModelo()
    {
        var opciones = new DbContextOptionsBuilder<ClinicaDbContext>()
            .UseMySql("Server=localhost;Database=modelo;User=u;Password=p;", new MySqlServerVersion(new Version(8, 0, 36)))
            .Options;
        using var contexto = new ClinicaDbContext(opciones);
        return contexto.Model;
    }

    private static int? LargoEnEf<T>(string propiedad) =>
        Modelo.FindEntityType(typeof(T))!.FindProperty(propiedad)!.GetMaxLength();

    [Fact]
    public void ConfiguracionEf_CuandoSeConstruyeElModelo_EntoncesUsaLosLargosDelDominio()
    {
        Assert.Equal(PacientePerfil.LongitudMaximaNombre, LargoEnEf<PacientePerfil>(nameof(PacientePerfil.Nombre)));
        Assert.Equal(PacientePerfil.LongitudMaximaApellido, LargoEnEf<PacientePerfil>(nameof(PacientePerfil.Apellido)));
        Assert.Equal(PacientePerfil.LongitudMaximaTelefono, LargoEnEf<PacientePerfil>(nameof(PacientePerfil.Telefono)));
        Assert.Equal(PacientePerfil.LongitudMaximaDomicilio, LargoEnEf<PacientePerfil>(nameof(PacientePerfil.Domicilio)));
        Assert.Equal(PacientePerfil.LongitudMaximaDni, LargoEnEf<PacientePerfil>(nameof(PacientePerfil.Dni)));
        Assert.Equal(Usuario.LongitudMaximaNombre, LargoEnEf<Usuario>(nameof(Usuario.Nombre)));
        Assert.Equal(Usuario.LongitudMaximaApellido, LargoEnEf<Usuario>(nameof(Usuario.Apellido)));
        Assert.Equal(Usuario.LongitudMaximaEmail, LargoEnEf<Usuario>(nameof(Usuario.Email)));
        Assert.Equal(OdontologoPerfil.LongitudMaximaMatricula, LargoEnEf<OdontologoPerfil>(nameof(OdontologoPerfil.Matricula)));
        Assert.Equal(OdontologoPerfil.LongitudMaximaEspecialidad, LargoEnEf<OdontologoPerfil>(nameof(OdontologoPerfil.Especialidad)));
        Assert.Equal(SecretariaPerfil.LongitudMaximaLegajo, LargoEnEf<SecretariaPerfil>(nameof(SecretariaPerfil.Legajo)));
    }
}
