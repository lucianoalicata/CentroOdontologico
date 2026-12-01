using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Paneles de inicio: recepción sin datos clínicos y odontólogo con sus alertas del día.</summary>
[Collection(ApiFixture.Coleccion)]
public class PanelesTests
{
    private const string Alerta = "Alergia a la penicilina (panel)";
    private readonly ApiFixture _api;

    public PanelesTests(ApiFixture api) => _api = api;

    private static string HoyEnClinica()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona)).ToString("yyyy-MM-dd");
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Paneles_CuandoHayTurnosYCobrosDelDia_EntoncesCadaRolVeSuResumen()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        var hoy = HoyEnClinica();

        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Panel", apellido = "Inicio", dni = "46000201", telefono = "3815550400", fechaNacimiento = "1985-03-03",
        });
        var pacienteId = (await Json(alta)).GetProperty("id").GetInt32();
        (await odontologo.PutAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/alertas",
            new { alertasMedicas = Alerta })).EnsureSuccessStatusCode();
        var entreTurno = await secretaria.PostAsJsonAsync("/api/turnos/entre-turnos", new { odontologoId, fecha = hoy, pacienteId, motivo = "Panel" });
        entreTurno.EnsureSuccessStatusCode();
        var turnoId = (await Json(entreTurno)).GetProperty("turno").GetProperty("id").GetInt32();

        var cargo = await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/cargos", new { concepto = "Panel", importe = 1234 });
        var cargoId = (await Json(cargo)).GetProperty("id").GetInt32();
        var antes = await secretaria.GetFromJsonAsync<JsonElement>("/api/paneles/recepcion");
        (await secretaria.PostAsJsonAsync($"/api/cargos/{cargoId}/pagos", new { monto = 1234, medio = "Efectivo" })).EnsureSuccessStatusCode();

        // Recepción: el turno aparece en las llegadas y el cobro suma al día; nunca las alertas médicas.
        var respuesta = await secretaria.GetAsync("/api/paneles/recepcion");
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.DoesNotContain(Alerta, texto);
        var recepcion = JsonDocument.Parse(texto).RootElement;
        Assert.Equal(hoy, recepcion.GetProperty("fecha").GetString());
        Assert.Contains(recepcion.GetProperty("profesionales").EnumerateArray(),
            p => p.GetProperty("odontologoId").GetInt32() == odontologoId && p.GetProperty("pendientes").GetInt32() >= 1);
        Assert.Equal(antes.GetProperty("cobros").GetProperty("total").GetDecimal() + 1234m,
            recepcion.GetProperty("cobros").GetProperty("total").GetDecimal());

        // Odontólogo: el turno en su agenda y la alerta del paciente del día.
        var panel = await odontologo.GetFromJsonAsync<JsonElement>("/api/paneles/odontologo");
        Assert.Contains(panel.GetProperty("agenda").EnumerateArray(), t => t.GetProperty("turnoId").GetInt32() == turnoId);
        var alerta = Assert.Single(panel.GetProperty("alertas").EnumerateArray(), a => a.GetProperty("pacienteId").GetInt32() == pacienteId);
        Assert.Equal(Alerta, alerta.GetProperty("alertas").GetString());

        // Atendido: pasa a los pacientes recientes del odontólogo.
        (await odontologo.PostAsync($"/api/turnos/{turnoId}/iniciar", null)).EnsureSuccessStatusCode();
        (await odontologo.PostAsync($"/api/turnos/{turnoId}/finalizar", null)).EnsureSuccessStatusCode();
        var luego = await odontologo.GetFromJsonAsync<JsonElement>("/api/paneles/odontologo");
        Assert.Contains(luego.GetProperty("pacientesRecientes").EnumerateArray(), p => p.GetProperty("pacienteId").GetInt32() == pacienteId);
    }

    [Fact]
    public async Task Indicadores_CuandoSeAtiendeYSeCobraEnElMes_EntoncesSumanAlMesActual()
    {
        var admin = await _api.ClienteComoAsync(Rol.Administrador);
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var antes = await admin.GetFromJsonAsync<JsonElement>("/api/paneles/indicadores");

        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Indicador", apellido = "Mensual", dni = "46000202", telefono = "3815550401", fechaNacimiento = "1986-04-04",
        });
        var pacienteId = (await Json(alta)).GetProperty("id").GetInt32();
        var cargo = await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/cargos", new { concepto = "Indicador", importe = 2000 });
        var cargoId = (await Json(cargo)).GetProperty("id").GetInt32();
        (await secretaria.PostAsJsonAsync($"/api/cargos/{cargoId}/pagos", new { monto = 500, medio = "Efectivo" })).EnsureSuccessStatusCode();

        var luego = await admin.GetFromJsonAsync<JsonElement>("/api/paneles/indicadores");

        Assert.Equal(antes.GetProperty("facturado").GetProperty("total").GetDecimal() + 2000m,
            luego.GetProperty("facturado").GetProperty("total").GetDecimal());
        Assert.Equal(antes.GetProperty("cobrado").GetDecimal() + 500m, luego.GetProperty("cobrado").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/paneles/indicadores?anio=2026&mes=13")).StatusCode);
    }
}
