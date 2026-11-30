using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Disponibilidad semanal: alta, edición y baja de franjas contra la API real.</summary>
[Collection(ApiFixture.Coleccion)]
public class HorariosTests
{
    private readonly ApiFixture _api;

    public HorariosTests(ApiFixture api) => _api = api;

    [Fact]
    public async Task Horarios_CuandoSeCreaEditaYBorraUnaFranja_EntoncesLaListaLoRefleja()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        var url = $"/api/odontologos/{odontologoId}/horarios";

        // Domingo: ningún otro escenario carga horarios ese día.
        var alta = await odontologo.PostAsJsonAsync(url, new { diaSemana = 7, horaInicio = "08:00", horaFin = "10:00", duracionTurnoMinutos = 30 });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var creado = await alta.Content.ReadFromJsonAsync<JsonElement>();
        var id = creado.GetProperty("id").GetInt32();
        Assert.Equal("Domingo", creado.GetProperty("diaSemana").GetString());

        var edicion = await odontologo.PutAsJsonAsync($"{url}/{id}", new { diaSemana = 7, horaInicio = "08:00", horaFin = "11:00", duracionTurnoMinutos = 30 });
        Assert.Equal(HttpStatusCode.OK, edicion.StatusCode);
        Assert.Equal("11:00", (await edicion.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("horaFin").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await odontologo.DeleteAsync($"{url}/{id}")).StatusCode);
        var lista = await odontologo.GetFromJsonAsync<JsonElement>(url);
        Assert.DoesNotContain(lista.EnumerateArray(), h => h.GetProperty("id").GetInt32() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await odontologo.DeleteAsync($"{url}/{id}")).StatusCode);
    }
}
