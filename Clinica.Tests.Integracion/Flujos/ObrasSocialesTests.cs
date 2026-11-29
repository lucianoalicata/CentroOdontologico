using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

[Collection(ApiFixture.Coleccion)]
public class ObrasSocialesTests
{
    private readonly ApiFixture _api;

    public ObrasSocialesTests(ApiFixture api) => _api = api;

    [Fact]
    public async Task ObrasSociales_CuandoArrancaLaApi_EntoncesHayUnaPorCadaCircuitoDeCobertura()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);

        var lista = await secretaria.GetFromJsonAsync<JsonElement>("/api/obras-sociales");
        var modalidades = lista.EnumerateArray()
            .ToDictionary(o => o.GetProperty("codigo").GetString()!, o => o.GetProperty("modalidad").GetString());

        Assert.Equal("PlanillaCirculo", modalidades["GALENO"]);
        Assert.Equal("PortalWeb", modalidades["OSDE"]);
        Assert.Equal("PortalWeb", modalidades["SANCOR"]);
    }

    [Fact]
    public async Task Afiliacion_CuandoSeRegistraYSeVerifica_EntoncesSoloLaActivaPuedeFacturarse()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var pacienteId = await CrearPacienteAsync(secretaria, "41000300");
        var osdeId = await ObraSocialIdAsync(secretaria, "OSDE");

        // Número terminado en 0: la verificación simulada lo informa suspendido.
        var alta = await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/afiliaciones",
            new { obraSocialId = osdeId, numeroAfiliado = "61234560", plan = "210" });
        alta.EnsureSuccessStatusCode();
        var afiliacionId = (await Json(alta)).GetProperty("id").GetInt32();

        var suspendida = await Json(await secretaria.PostAsync($"/api/afiliaciones/{afiliacionId}/verificar", null));
        Assert.Equal("Suspendida", suspendida.GetProperty("estadoVerificacion").GetString());
        Assert.False(suspendida.GetProperty("puedeFacturarse").GetBoolean());

        // Al corregir el número vuelve a quedar sin verificar; la nueva verificación la activa.
        var corregida = await Json(await secretaria.PutAsJsonAsync($"/api/afiliaciones/{afiliacionId}",
            new { numeroAfiliado = "61234561", plan = "210" }));
        Assert.Equal("SinVerificar", corregida.GetProperty("estadoVerificacion").GetString());

        var activa = await Json(await secretaria.PostAsync($"/api/afiliaciones/{afiliacionId}/verificar", null));
        Assert.True(activa.GetProperty("puedeFacturarse").GetBoolean());

        // Una segunda afiliación a la misma obra social se rechaza.
        var duplicada = await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/afiliaciones",
            new { obraSocialId = osdeId, numeroAfiliado = "999999" });
        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);
    }

    internal static async Task<int> CrearPacienteAsync(HttpClient cliente, string dni)
    {
        var alta = await cliente.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Prueba", apellido = "Cobertura", dni, telefono = "3810000000", fechaNacimiento = "1990-01-01",
        });
        alta.EnsureSuccessStatusCode();
        return (await Json(alta)).GetProperty("id").GetInt32();
    }

    internal static async Task<int> ObraSocialIdAsync(HttpClient cliente, string codigo)
    {
        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/obras-sociales");
        return lista.EnumerateArray().Single(o => o.GetProperty("codigo").GetString() == codigo).GetProperty("id").GetInt32();
    }

    internal static async Task<JsonElement> Json(HttpResponseMessage respuesta)
    {
        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }
}
