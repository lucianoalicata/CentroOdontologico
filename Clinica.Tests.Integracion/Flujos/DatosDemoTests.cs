using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Identidad.Seguridad;
using Clinica.Infraestructura.Persistencia;
using Clinica.Tests.Integracion.Infraestructura;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>
/// Datos de demostración sobre una base propia (en el mismo contenedor), para no mezclarlos con los
/// de las demás pruebas: se cargan completos, respetan las reglas y son idempotentes.
/// </summary>
[Collection(ApiFixture.Coleccion)]
public class DatosDemoTests
{
    private readonly ApiFixture _api;

    public DatosDemoTests(ApiFixture api) => _api = api;

    private ClinicaDbContext NuevaBase()
    {
        var cadena = new MySqlConnectionStringBuilder(_api.CadenaConexion)
        {
            Database = "sigo_demo",
            UserID = "root",
        }.ConnectionString;
        var opciones = new DbContextOptionsBuilder<ClinicaDbContext>()
            .UseMySql(cadena, ServerVersion.AutoDetect(cadena))
            .Options;
        return new ClinicaDbContext(opciones);
    }

    [Fact]
    public async Task DatosDemo_CuandoLaBaseEstaVacia_EntoncesCargaUnaOperacionCompletaUnaSolaVez()
    {
        await using var db = NuevaBase();
        await db.Database.EnsureDeletedAsync();
        await InicializadorBaseDatos.PrepararAsync(db, aplicarMigraciones: true);
        await DbSeeder.SeedAsync(db, new PasswordHasher(), ApiFixture.Password);

        await DatosDemoSeeder.SeedAsync(db);
        await DatosDemoSeeder.SeedAsync(db); // idempotente

        Assert.Equal(6, await db.Pacientes.CountAsync());
        Assert.True(await db.Turnos.CountAsync(t => t.Estado == EstadoTurno.Finalizado) >= 6);
        Assert.True(await db.Turnos.AnyAsync(t => t.Estado == EstadoTurno.Ausente));
        Assert.True(await db.Turnos.AnyAsync(t => t.HoraLlegada != null));
        Assert.Equal(6, await db.EntradasHistoriaClinica.CountAsync());
        Assert.True(await db.EntradasHistoriaClinica.AllAsync(e => e.FechaCreacion < DateTime.UtcNow.AddHours(-1)));
        Assert.Equal(4, await db.Odontogramas.CountAsync());
        Assert.Equal(5, await db.Cargos.CountAsync());
        Assert.True(await db.Cargos.AnyAsync(c => c.ObraSocialId != null));
        Assert.True(await db.Cuotas.AnyAsync());
        Assert.True(await db.Pagos.AnyAsync(p => p.Medio == MedioPago.Credito));
        Assert.Equal(1, await db.Presupuestos.CountAsync());

        await db.Database.EnsureDeletedAsync();
    }

    [Theory]
    [InlineData("2026-11-30", -1, "2026-11-27")] // lunes -> viernes anterior
    [InlineData("2026-11-27", 1, "2026-11-30")]  // viernes -> lunes siguiente
    [InlineData("2026-11-25", -2, "2026-11-23")]
    public void DiaHabil_CuandoCruzaUnFinDeSemana_EntoncesLoSalta(string desde, int dias, string esperado)
    {
        Assert.Equal(DateOnly.Parse(esperado), DatosDemoSeeder.DiaHabil(DateOnly.Parse(desde), dias));
    }
}
