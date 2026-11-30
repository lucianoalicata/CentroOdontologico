using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>
/// Consulta clínica en un turno nuevo: atenciones anteriores con su profesional, correcciones
/// auditables y el odontograma tal como estaba en una fecha pasada.
/// </summary>
[Collection(ApiFixture.Coleccion)]
public class ConsultaClinicaTests
{
    private readonly ApiFixture _api;

    public ConsultaClinicaTests(ApiFixture api) => _api = api;

    private async Task<int> CrearPacienteAsync(string dni)
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Consulta", apellido = "Clínica", dni, telefono = "3810000000", fechaNacimiento = "1985-01-01",
        });
        alta.EnsureSuccessStatusCode();
        return (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Correccion_CuandoSeCorrigeUnaEntrada_EntoncesQuedaAuditadaYSoloSeCorrigeLaUltimaVersion()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync("45000101");
        var url = $"/api/pacientes/{pacienteId}/historia-clinica/entradas";

        var original = await odontologo.PostAsJsonAsync(url, new { pacienteId, comentario = "Obturación en 36" });
        var originalId = (await original.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var sinMotivo = await odontologo.PostAsJsonAsync(url, new
        {
            pacienteId, corrigeEntradaId = originalId, prestaciones = new[] { new { prestacionId = await PrestacionAsync(odontologo) } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, sinMotivo.StatusCode);
        Assert.Contains("explicar el cambio", await sinMotivo.Content.ReadAsStringAsync());

        var correccion = await odontologo.PostAsJsonAsync(url, new
        {
            pacienteId, corrigeEntradaId = originalId, comentario = "Corrijo: la obturación fue en la 46",
        });
        Assert.Equal(HttpStatusCode.Created, correccion.StatusCode);
        var correccionId = (await correccion.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var otraVez = await odontologo.PostAsJsonAsync(url, new { pacienteId, corrigeEntradaId = originalId, comentario = "Otra" });
        Assert.Equal(HttpStatusCode.BadRequest, otraVez.StatusCode);

        // La evolución muestra quién atendió y qué entrada corrige a cuál.
        var evolucion = await odontologo.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacienteId}/historia-clinica/evolucion");
        var primera = evolucion.EnumerateArray().Single(e => e.GetProperty("id").GetInt32() == originalId);
        Assert.Equal(correccionId, primera.GetProperty("corregidaPorEntradaId").GetInt32());
        Assert.False(string.IsNullOrEmpty(primera.GetProperty("odontologo").GetString()));
        Assert.False(primera.GetProperty("puedeCorregir").GetBoolean());
        var ultima = evolucion.EnumerateArray().Single(e => e.GetProperty("id").GetInt32() == correccionId);
        Assert.True(ultima.GetProperty("puedeCorregir").GetBoolean());
    }

    [Fact]
    public async Task Odontograma_CuandoSePideHastaAyer_EntoncesNoMuestraLoRegistradoHoyYEsDeSoloLectura()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync("45000102");
        var urlOdontograma = $"/api/odontograma/pacientes/{pacienteId}";
        (await odontologo.GetAsync(urlOdontograma)).EnsureSuccessStatusCode();
        var condiciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/odontograma/condiciones");
        var caries = condiciones.EnumerateArray().Single(c => c.GetProperty("codigo").GetString() == "CAR").GetProperty("id").GetInt32();
        (await odontologo.PostAsJsonAsync($"{urlOdontograma}/piezas/estados", new
        {
            tipoOdontograma = "Inicial", codigoFdi = 16, condicionDentalId = caries, etapa = "Existente", superficie = "Oclusal",
        })).EnsureSuccessStatusCode();

        var ayer = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2).ToString("yyyy-MM-dd");
        var historico = await odontologo.GetFromJsonAsync<JsonElement>($"{urlOdontograma}?tipo=Inicial&hasta={ayer}");
        var actual = await odontologo.GetFromJsonAsync<JsonElement>($"{urlOdontograma}?tipo=Inicial");

        Assert.Empty(historico.GetProperty("piezas").EnumerateArray());
        Assert.False(historico.GetProperty("admiteRegistros").GetBoolean());
        Assert.Single(actual.GetProperty("piezas").EnumerateArray());
    }

    private static async Task<int> PrestacionAsync(HttpClient cliente)
    {
        var prestaciones = await cliente.GetFromJsonAsync<JsonElement>("/api/prestaciones");
        return prestaciones[0].GetProperty("id").GetInt32();
    }
}
