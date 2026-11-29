using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;
using static Clinica.Tests.Integracion.Flujos.ObrasSocialesTests;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Los dos circuitos con obra social: planilla para el Círculo (Galeno) y carga en portal (OSDE).</summary>
[Collection(ApiFixture.Coleccion)]
public class PresentacionesTests
{
    private readonly ApiFixture _api;

    public PresentacionesTests(ApiFixture api) => _api = api;

    private static DateOnly HoyEnClinica() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

    /// <summary>Paciente afiliado y verificado, con una atención facturada a la obra social.</summary>
    private async Task<int> CargoCubiertoAsync(string dni, string codigoObraSocial)
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync(secretaria, dni);

        var afiliacion = await Json(await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/afiliaciones",
            new { obraSocialId = await ObraSocialIdAsync(secretaria, codigoObraSocial), numeroAfiliado = "71234567" }));
        var afiliacionId = afiliacion.GetProperty("id").GetInt32();
        await Json(await secretaria.PostAsync($"/api/afiliaciones/{afiliacionId}/verificar", null));

        var prestaciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/prestaciones");
        var entrada = await Json(await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas",
            new { pacienteId, prestaciones = new[] { new { prestacionId = prestaciones[1].GetProperty("id").GetInt32(), piezaDental = 21 } } }));

        var cargo = await Json(await secretaria.PostAsJsonAsync("/api/cargos/atencion",
            new { entradaId = entrada.GetProperty("id").GetInt32(), afiliacionId }));
        return cargo.GetProperty("id").GetInt32();
    }

    private async Task<JsonElement> ArmarAsync(HttpClient cliente, string codigoObraSocial)
    {
        var hoy = HoyEnClinica();
        return await Json(await cliente.PostAsJsonAsync("/api/presentaciones/armar",
            new { obraSocialId = await ObraSocialIdAsync(cliente, codigoObraSocial), anio = hoy.Year, mes = hoy.Month }));
    }

    [Fact]
    public async Task Planilla_CuandoSePresentaEnElCirculoYSeRegistraElResultado_EntoncesSeCierraYElCargoNoSeAnula()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var cargoId = await CargoCubiertoAsync("41000500", "GALENO");

        var armada = await ArmarAsync(secretaria, "GALENO");
        var id = armada.GetProperty("id").GetInt32();
        Assert.Equal("PlanillaCirculo", armada.GetProperty("modalidad").GetString());
        Assert.Contains(armada.GetProperty("items").EnumerateArray(), i => i.GetProperty("cargoId").GetInt32() == cargoId);

        // Las planillas no se cargan en portal.
        var item = armada.GetProperty("items")[0].GetProperty("itemCargoId").GetInt32();
        Assert.Equal(HttpStatusCode.BadRequest, (await secretaria.PostAsJsonAsync(
            $"/api/presentaciones/{id}/items/{item}/cargado-en-portal", new { codigoAutorizacion = "X" })).StatusCode);

        var presentada = await Json(await secretaria.PostAsync($"/api/presentaciones/{id}/presentar", null));
        Assert.Equal("Presentada", presentada.GetProperty("estado").GetString());

        // Ya presentado a la obra social, el cargo no se puede anular.
        Assert.Equal(HttpStatusCode.BadRequest, (await secretaria.PostAsJsonAsync(
            $"/api/cargos/{cargoId}/anular", new { motivo = "Error" })).StatusCode);

        JsonElement ultima = presentada;
        foreach (var i in presentada.GetProperty("items").EnumerateArray())
            ultima = await Json(await secretaria.PostAsJsonAsync(
                $"/api/presentaciones/{id}/items/{i.GetProperty("itemCargoId").GetInt32()}/resultado", new { aceptado = true }));

        Assert.Equal("Cerrada", ultima.GetProperty("estado").GetString());
        Assert.Equal(ultima.GetProperty("totalPresentado").GetDecimal(), ultima.GetProperty("totalAceptado").GetDecimal());
    }

    [Fact]
    public async Task Portal_CuandoFaltaCargarPrestaciones_EntoncesNoSePresentaHastaCargarlas()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        await CargoCubiertoAsync("41000501", "SANCOR");

        var armada = await ArmarAsync(secretaria, "SANCOR");
        var id = armada.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.BadRequest, (await secretaria.PostAsync($"/api/presentaciones/{id}/presentar", null)).StatusCode);

        var numero = 1;
        foreach (var i in armada.GetProperty("items").EnumerateArray())
            await Json(await secretaria.PostAsJsonAsync(
                $"/api/presentaciones/{id}/items/{i.GetProperty("itemCargoId").GetInt32()}/cargado-en-portal",
                new { codigoAutorizacion = $"SAN-{numero++}" }));

        var presentada = await Json(await secretaria.PostAsync($"/api/presentaciones/{id}/presentar", null));
        Assert.Equal("Presentada", presentada.GetProperty("estado").GetString());
        Assert.All(presentada.GetProperty("items").EnumerateArray(),
            i => Assert.StartsWith("SAN-", i.GetProperty("codigoAutorizacion").GetString()));
    }
}
