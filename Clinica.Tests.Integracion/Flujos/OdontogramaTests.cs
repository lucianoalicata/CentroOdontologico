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

    [Fact]
    public async Task RegistrarEstado_CuandoLaSuperficieNoExisteEnLaPieza_EntoncesResponde400()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync("42000103");
        var caries = await CondicionAsync(odontologo, "CAR");

        var respuesta = await odontologo.PostAsJsonAsync(UrlEstados(pacienteId), new
        {
            tipoOdontograma = "Inicial", codigoFdi = 11, condicionDentalId = caries, etapa = "Existente", superficie = "Oclusal",
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("La pieza 11 no tiene superficie oclusal", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Odontograma_CuandoSeRecorreInicialYEvolutivo_EntoncesRespetaLasReglasYConservaElHistorial()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync("42000104");
        var caries = await CondicionAsync(odontologo, "CAR");
        var ausente = await CondicionAsync(odontologo, "AUS");

        // 1. Antes de cerrar el inicial, el evolutivo es de solo lectura y no admite registros.
        var evolutivoAntes = await Json(await odontologo.GetAsync($"{UrlOdontograma(pacienteId)}?tipo=Evolutivo"));
        Assert.False(evolutivoAntes.GetProperty("admiteRegistros").GetBoolean());
        var prematuro = await odontologo.PostAsJsonAsync(UrlEstados(pacienteId), new
        {
            tipoOdontograma = "Evolutivo", codigoFdi = 16, condicionDentalId = caries, etapa = "Realizado", superficie = "Oclusal",
        });
        Assert.Equal(HttpStatusCode.BadRequest, prematuro.StatusCode);

        // 2. Se carga el inicial (dentición permanente y temporal) y se quita un registro cargado por error.
        await RegistrarAsync(odontologo, pacienteId, "Inicial", 16, caries, "Existente", "Oclusal");
        await RegistrarAsync(odontologo, pacienteId, "Inicial", 55, caries, "Existente", "Oclusal");
        var conError = await RegistrarAsync(odontologo, pacienteId, "Inicial", 38, ausente, "Existente", null);
        var estadoErroneo = conError.GetProperty("piezas").EnumerateArray()
            .Single(p => p.GetProperty("codigoFdi").GetInt32() == 38).GetProperty("estados")[0].GetProperty("id").GetInt32();
        var quitado = await odontologo.DeleteAsync(
            $"{UrlOdontograma(pacienteId)}/inicial/piezas/38/estados/{estadoErroneo}");
        Assert.Equal(HttpStatusCode.OK, quitado.StatusCode);
        Assert.Equal([16, 55], (await Json(quitado)).GetProperty("piezas").EnumerateArray()
            .Select(p => p.GetProperty("codigoFdi").GetInt32()));

        // 3. Al cerrarlo queda inmutable.
        var cerrado = await Json(await odontologo.PostAsync($"{UrlOdontograma(pacienteId)}/inicial/cerrar", null));
        Assert.True(cerrado.GetProperty("estaCerrado").GetBoolean());
        Assert.False(cerrado.GetProperty("admiteRegistros").GetBoolean());
        var tardio = await odontologo.PostAsJsonAsync(UrlEstados(pacienteId), new
        {
            tipoOdontograma = "Inicial", codigoFdi = 17, condicionDentalId = caries, etapa = "Existente", superficie = "Oclusal",
        });
        Assert.Equal(HttpStatusCode.BadRequest, tardio.StatusCode);

        // 4. El evolutivo parte del inicial y cada cambio queda en el historial.
        await RegistrarAsync(odontologo, pacienteId, "Evolutivo", 16, caries, "Planificado", "Oclusal");
        var evolutivo = await RegistrarAsync(odontologo, pacienteId, "Evolutivo", 16, caries, "Realizado", "Oclusal");
        Assert.True(evolutivo.GetProperty("admiteRegistros").GetBoolean());
        var pieza16 = evolutivo.GetProperty("piezas").EnumerateArray().Single(p => p.GetProperty("codigoFdi").GetInt32() == 16);
        Assert.Equal("Realizado", Assert.Single(pieza16.GetProperty("estados").EnumerateArray()).GetProperty("etapa").GetString());
        Assert.Contains(evolutivo.GetProperty("piezas").EnumerateArray(), p => p.GetProperty("codigoFdi").GetInt32() == 55);

        var historial = await odontologo.GetFromJsonAsync<JsonElement>($"{UrlOdontograma(pacienteId)}/piezas/16/historial");
        Assert.Equal(
            ["Evolutivo:Realizado", "Evolutivo:Planificado", "Inicial:Existente"],
            historial.EnumerateArray().Select(h =>
                $"{h.GetProperty("tipoOdontograma").GetString()}:{h.GetProperty("etapa").GetString()}"));

        // 5. Los registros del evolutivo no se quitan.
        var estadoEvolutivo = pieza16.GetProperty("estados")[0].GetProperty("id").GetInt32();
        var quitarEvolutivo = await odontologo.DeleteAsync(
            $"{UrlOdontograma(pacienteId)}/inicial/piezas/16/estados/{estadoEvolutivo}");
        Assert.Equal(HttpStatusCode.BadRequest, quitarEvolutivo.StatusCode);
    }

    private static async Task<JsonElement> RegistrarAsync(
        HttpClient cliente, int pacienteId, string tipo, int codigoFdi, int condicionId, string etapa, string? superficie)
    {
        var respuesta = await cliente.PostAsJsonAsync(UrlEstados(pacienteId), new
        {
            tipoOdontograma = tipo, codigoFdi, condicionDentalId = condicionId, etapa, superficie,
        });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await Json(respuesta);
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

    private static string UrlOdontograma(int pacienteId) => $"/api/odontograma/pacientes/{pacienteId}";

    private static string UrlEstados(int pacienteId) => $"{UrlOdontograma(pacienteId)}/piezas/estados";

    private static async Task<JsonElement> Json(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();
}
