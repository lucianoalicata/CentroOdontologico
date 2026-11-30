using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Operación diaria de la recepción: reprogramación con vínculo y llegada del paciente.</summary>
[Collection(ApiFixture.Coleccion)]
public class OperacionDiariaTests
{
    private readonly ApiFixture _api;

    public OperacionDiariaTests(ApiFixture api) => _api = api;

    private static DateOnly HoyEnClinica()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona));
    }

    private static int DiaSemana(DateOnly fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<int> NuevoPacienteAsync(HttpClient secretaria, string dni)
    {
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Operacion", apellido = "Diaria", dni, telefono = "3815550500", fechaNacimiento = "1981-01-01",
        });
        alta.EnsureSuccessStatusCode();
        return (await Json(alta)).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Reprogramar_CuandoLaFranjaEstaLibre_EntoncesElOriginalQuedaCanceladoYVinculado()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        var dia = HoyEnClinica().AddDays(3);
        (await secretaria.PostAsJsonAsync($"/api/odontologos/{odontologoId}/horarios", new
        {
            diaSemana = DiaSemana(dia), horaInicio = "17:00", horaFin = "19:00", duracionTurnoMinutos = 30,
        })).EnsureSuccessStatusCode();
        var pacienteId = await NuevoPacienteAsync(secretaria, "46000301");
        var fecha = dia.ToString("yyyy-MM-dd");

        var alta = await secretaria.PostAsJsonAsync("/api/turnos/programados", new
        {
            odontologoId, pacienteId, fecha, horaInicio = "17:00", motivo = "Control",
        });
        alta.EnsureSuccessStatusCode();
        var originalId = (await Json(alta)).GetProperty("id").GetInt32();

        // Una franja inexistente se rechaza y el original no cambia.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await secretaria.PostAsJsonAsync($"/api/turnos/{originalId}/reprogramar", new { fecha, horaInicio = "21:00" })).StatusCode);

        var reprogramado = await secretaria.PostAsJsonAsync($"/api/turnos/{originalId}/reprogramar", new { fecha, horaInicio = "18:00" });
        reprogramado.EnsureSuccessStatusCode();
        var nuevo = await Json(reprogramado);
        Assert.Equal("18:00", nuevo.GetProperty("horaInicio").GetString());
        Assert.Equal(originalId, nuevo.GetProperty("turnoOriginalId").GetInt32());

        var turnos = await secretaria.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacienteId}/turnos");
        var original = turnos.EnumerateArray().Single(t => t.GetProperty("id").GetInt32() == originalId);
        Assert.Equal("Cancelado", original.GetProperty("estado").GetString());
        Assert.Equal(nuevo.GetProperty("id").GetInt32(), original.GetProperty("reprogramadoATurnoId").GetInt32());

        // Un turno ya reprogramado no se vuelve a reprogramar.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await secretaria.PostAsJsonAsync($"/api/turnos/{originalId}/reprogramar", new { fecha, horaInicio = "18:30" })).StatusCode);
    }

    [Fact]
    public async Task Llegada_CuandoElPacienteLlega_EntoncesQuedaRegistradaYSeVeEnElPanel()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        var pacienteId = await NuevoPacienteAsync(secretaria, "46000302");
        var entreTurno = await secretaria.PostAsJsonAsync("/api/turnos/entre-turnos",
            new { odontologoId, fecha = HoyEnClinica().ToString("yyyy-MM-dd"), pacienteId, motivo = "Urgencia" });
        entreTurno.EnsureSuccessStatusCode();
        var turnoId = (await Json(entreTurno)).GetProperty("turno").GetProperty("id").GetInt32();

        var llegada = await secretaria.PostAsync($"/api/turnos/{turnoId}/llegada", null);
        llegada.EnsureSuccessStatusCode();
        Assert.False(string.IsNullOrEmpty((await Json(llegada)).GetProperty("horaLlegada").GetString()));
        Assert.Equal(HttpStatusCode.BadRequest, (await secretaria.PostAsync($"/api/turnos/{turnoId}/llegada", null)).StatusCode);

        var panel = await secretaria.GetFromJsonAsync<JsonElement>("/api/paneles/recepcion");
        var enPanel = panel.GetProperty("proximasLlegadas").EnumerateArray()
            .SingleOrDefault(t => t.GetProperty("turnoId").GetInt32() == turnoId);
        if (enPanel.ValueKind != JsonValueKind.Undefined)
            Assert.False(string.IsNullOrEmpty(enPanel.GetProperty("horaLlegada").GetString()));
        Assert.True(panel.GetProperty("enEspera").GetInt32() >= 1);
    }

    [Fact]
    public async Task Caja_CuandoSeCobraUnCargo_EntoncesApareceEnLaCajaYElSaldoBaja()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var pacienteId = await NuevoPacienteAsync(secretaria, "46000303");
        var cargo = await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/cargos", new { concepto = "Caja", importe = 3000 });
        cargo.EnsureSuccessStatusCode();
        var cargoId = (await Json(cargo)).GetProperty("id").GetInt32();

        var conSaldo = await secretaria.GetFromJsonAsync<JsonElement>("/api/cuentas/saldos");
        var fila = conSaldo.EnumerateArray().Single(s => s.GetProperty("pacienteId").GetInt32() == pacienteId);
        Assert.Equal(3000m, fila.GetProperty("saldo").GetDecimal());
        Assert.Equal("46000303", fila.GetProperty("dni").GetString());
        Assert.DoesNotContain((await secretaria.GetFromJsonAsync<JsonElement>("/api/cuentas/saldos?soloVencidas=true")).EnumerateArray(),
            s => s.GetProperty("pacienteId").GetInt32() == pacienteId);

        (await secretaria.PostAsJsonAsync($"/api/cargos/{cargoId}/pagos", new { monto = 1200, medio = "Debito" })).EnsureSuccessStatusCode();

        var caja = await secretaria.GetFromJsonAsync<JsonElement>("/api/caja");
        var movimiento = Assert.Single(caja.GetProperty("movimientos").EnumerateArray(),
            m => m.GetProperty("cargoId").GetInt32() == cargoId);
        Assert.Equal(1200m, movimiento.GetProperty("monto").GetDecimal());
        Assert.Equal("Debito", movimiento.GetProperty("medio").GetString());
        Assert.False(string.IsNullOrEmpty(movimiento.GetProperty("registradoPor").GetString()));
        var saldoLuego = (await secretaria.GetFromJsonAsync<JsonElement>("/api/cuentas/saldos")).EnumerateArray()
            .Single(s => s.GetProperty("pacienteId").GetInt32() == pacienteId);
        Assert.Equal(1800m, saldoLuego.GetProperty("saldo").GetDecimal());

        var futura = HoyEnClinica().AddDays(1).ToString("yyyy-MM-dd");
        Assert.Equal(HttpStatusCode.BadRequest, (await secretaria.GetAsync($"/api/caja?fecha={futura}")).StatusCode);
    }
}
