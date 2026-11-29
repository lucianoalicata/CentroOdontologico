using Clinica.Infraestructura.Persistencia;
using Clinica.Tests.Integracion.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinica.Tests.Integracion.Flujos;

[Collection(ApiFixture.Coleccion)]
public class ConfiguracionTests
{
    private readonly ApiFixture _api;

    public ConfiguracionTests(ApiFixture api) => _api = api;

    [Fact]
    public async Task Api_CuandoArrancaEnPruebas_EntoncesUsaLaBaseDelContenedorYLaDejaMigrada()
    {
        using var scope = _api.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();

        // Protección: las pruebas nunca deben tocar la base local del desarrollador.
        Assert.Contains("sigo_integracion", db.Database.GetConnectionString());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.True(await db.CondicionesDentales.CountAsync() >= 9);
    }
}
