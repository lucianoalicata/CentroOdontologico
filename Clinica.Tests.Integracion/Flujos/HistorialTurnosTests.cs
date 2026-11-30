using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Historial de turnos atendidos: filtros, facturación y detalle administrativo sin datos clínicos.</summary>
[Collection(ApiFixture.Coleccion)]
public class HistorialTurnosTests
{
    private const string ComentarioClinico = "Dato clinico reservado del historial";
    private readonly ApiFixture _api;

    public HistorialTurnosTests(ApiFixture api) => _api = api;

    private static string HoyEnClinica()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona)).ToString("yyyy-MM-dd");
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Historial_CuandoSeAtiendeYFacturaUnTurno_EntoncesSeEncuentraConCadaFiltroYElDetalleNoTieneDatosClinicos()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        const string dni = "46000101";
        var hoy = HoyEnClinica();

        // Atención completa de un entre-turno con una prestación.
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Historial", apellido = "Turnero", dni, telefono = "3815550300", fechaNacimiento = "1979-09-09",
        });
        var pacienteId = (await Json(alta)).GetProperty("id").GetInt32();
        var entreTurno = await secretaria.PostAsJsonAsync("/api/turnos/entre-turnos", new { odontologoId, fecha = hoy, pacienteId, motivo = "Control" });
        entreTurno.EnsureSuccessStatusCode();
        var turnoId = (await Json(entreTurno)).GetProperty("turno").GetProperty("id").GetInt32();
        (await odontologo.PostAsync($"/api/turnos/{turnoId}/iniciar", null)).EnsureSuccessStatusCode();
        var prestaciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/prestaciones");
        var entrada = await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas", new
        {
            pacienteId, comentario = ComentarioClinico, turnoId,
            prestaciones = new[] { new { prestacionId = prestaciones[0].GetProperty("id").GetInt32(), piezaDental = 26 } },
        });
        entrada.EnsureSuccessStatusCode();
        var entradaId = (await Json(entrada)).GetProperty("id").GetInt32();
        (await odontologo.PostAsync($"/api/turnos/{turnoId}/finalizar", null)).EnsureSuccessStatusCode();

        string Url(string extra) => $"/api/turnos/historial?desde={hoy}&hasta={hoy}&paciente={dni}{extra}";

        // 1. Sin facturar: aparece en la bandeja y no en particulares.
        var sinFacturar = await secretaria.GetFromJsonAsync<JsonElement>(Url("&estado=Finalizado&cobertura=SinFacturar"));
        var fila = Assert.Single(sinFacturar.GetProperty("items").EnumerateArray());
        Assert.Equal(turnoId, fila.GetProperty("turnoId").GetInt32());
        Assert.True(fila.GetProperty("tieneAtencion").GetBoolean());
        Assert.False(fila.GetProperty("facturado").GetBoolean());
        Assert.Empty((await secretaria.GetFromJsonAsync<JsonElement>(Url("&cobertura=Particular"))).GetProperty("items").EnumerateArray());

        // 2. Facturada como particular: cambia de bandeja e informa importe y saldo.
        (await secretaria.PostAsJsonAsync("/api/cargos/atencion", new { entradaId })).EnsureSuccessStatusCode();
        var particular = await secretaria.GetFromJsonAsync<JsonElement>(Url("&cobertura=Particular"));
        var facturada = Assert.Single(particular.GetProperty("items").EnumerateArray());
        Assert.Equal("Particular", facturada.GetProperty("cobertura").GetString());
        Assert.True(facturada.GetProperty("montoPaciente").GetDecimal() > 0);
        Assert.Equal(facturada.GetProperty("montoPaciente").GetDecimal(), facturada.GetProperty("saldo").GetDecimal());
        Assert.Empty((await secretaria.GetFromJsonAsync<JsonElement>(Url("&cobertura=SinFacturar"))).GetProperty("items").EnumerateArray());

        // 3. Detalle administrativo: prestaciones y cargo, nunca el comentario clínico.
        var detalle = await secretaria.GetAsync($"/api/turnos/{turnoId}/detalle-administrativo");
        var texto = await detalle.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, detalle.StatusCode);
        Assert.DoesNotContain(ComentarioClinico, texto);
        var cuerpo = JsonDocument.Parse(texto).RootElement;
        Assert.Equal(26, Assert.Single(cuerpo.GetProperty("prestaciones").EnumerateArray()).GetProperty("piezaDental").GetInt32());
        Assert.Single(cuerpo.GetProperty("cargos").EnumerateArray());

        // 4. El odontólogo ve sus turnos y no puede pedir los de otro profesional.
        var propios = await odontologo.GetFromJsonAsync<JsonElement>(Url(""));
        Assert.Single(propios.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden,
            (await odontologo.GetAsync(Url("&odontologoId=999999"))).StatusCode);
    }

    [Fact]
    public async Task Historial_CuandoElRangoSuperaLos92Dias_EntoncesResponde400()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);

        var respuesta = await secretaria.GetAsync("/api/turnos/historial?desde=2026-01-01&hasta=2026-06-30");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("92 días", await respuesta.Content.ReadAsStringAsync());
    }
}
