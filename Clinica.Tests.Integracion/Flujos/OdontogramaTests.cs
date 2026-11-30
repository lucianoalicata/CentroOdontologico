using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>
/// Odontograma contra la API real: formato de las superficies, reglas del inicial y del evolutivo,
/// e historial por pieza.
/// </summary>
[Collection(ApiFixture.Coleccion)]
public class OdontogramaTests
{
    private readonly ApiFixture _api;

    public OdontogramaTests(ApiFixture api) => _api = api;

    [Fact]
    public async Task RegistrarEstado_CuandoLaSuperficieNoEsUnNombreValido_EntoncesResponde400ConMensajeLegible()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync("42000101");
        var caries = await CondicionAsync(odontologo, "CAR");

        // Es el cuerpo que enviaba el frontend antes de la corrección.
        var respuesta = await odontologo.PostAsJsonAsync(UrlEstados(pacienteId), new
        {
            tipoOdontograma = "Inicial", codigoFdi = 16, condicionDentalId = caries, etapa = "Existente", superficie = "O",
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("El valor de 'superficie' no es válido.", texto);
        Assert.DoesNotContain("Clinica.", texto);
    }

    [Fact]
    public async Task RegistrarEstado_CuandoLaSuperficieViajaPorNombre_EntoncesSeGuardaYSeDevuelveIgual()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync("42000102");
        var caries = await CondicionAsync(odontologo, "CAR");

        var respuesta = await odontologo.PostAsJsonAsync(UrlEstados(pacienteId), new
        {
            tipoOdontograma = "Inicial", codigoFdi = 16, condicionDentalId = caries, etapa = "Existente", superficie = "Oclusal",
        });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var estado = (await Json(respuesta)).GetProperty("piezas")[0].GetProperty("estados")[0];
        Assert.Equal("Oclusal", estado.GetProperty("superficie").GetString());
    }

    private async Task<int> CrearPacienteAsync(string dni)
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Prueba", apellido = "Odontograma", dni, telefono = "3810000000", fechaNacimiento = "1990-01-01",
        });
        alta.EnsureSuccessStatusCode();
        return (await Json(alta)).GetProperty("id").GetInt32();
    }

    private static async Task<int> CondicionAsync(HttpClient cliente, string codigo)
    {
        var condiciones = await cliente.GetFromJsonAsync<JsonElement>("/api/odontograma/condiciones");
        return condiciones.EnumerateArray().Single(c => c.GetProperty("codigo").GetString() == codigo)
            .GetProperty("id").GetInt32();
    }

    private static string UrlEstados(int pacienteId) => $"/api/odontograma/pacientes/{pacienteId}/piezas/estados";

    private static async Task<JsonElement> Json(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();
}
