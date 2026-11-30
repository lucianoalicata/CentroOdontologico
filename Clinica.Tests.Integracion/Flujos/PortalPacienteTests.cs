using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Portal del paciente contra la API real: reserva, consulta y cancelación de turnos.</summary>
[Collection(ApiFixture.Coleccion)]
public class PortalPacienteTests
{
    private readonly ApiFixture _api;

    public PortalPacienteTests(ApiFixture api) => _api = api;

    private static DateOnly HoyEnClinica()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona));
    }

    /// <summary>DiaSemana del dominio: 1 = lunes ... 7 = domingo.</summary>
    private static int DiaSemana(DateOnly fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    /// <summary>Paciente nuevo con cuenta web propia, para no depender de otros escenarios.</summary>
    private async Task<HttpClient> NuevoPacienteAsync(string dni)
    {
        var registro = await _api.ClienteAnonimo().PostAsJsonAsync("/api/auth/registro", new
        {
            email = $"portal{dni}@correo.test", password = "clave2026", nombre = "Portal", apellido = "Paciente",
            dni, telefono = "3815550200", fechaNacimiento = "1988-07-01",
        });
        registro.EnsureSuccessStatusCode();
        var token = (await registro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        var cliente = _api.ClienteAnonimo();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    [Fact]
    public async Task Turnos_CuandoElPacienteReservaYCancela_EntoncesRespetaLaDisponibilidadYSusReglas()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        // Dentro de dos días siempre hay más de 24 horas: se puede reservar y cancelar.
        var dia = HoyEnClinica().AddDays(2);
        var horario = await secretaria.PostAsJsonAsync($"/api/odontologos/{odontologoId}/horarios", new
        {
            diaSemana = DiaSemana(dia), horaInicio = "14:00", horaFin = "16:00", duracionTurnoMinutos = 30,
        });
        horario.EnsureSuccessStatusCode();
        var paciente = await NuevoPacienteAsync("44000101");

        // 1. Profesionales y disponibilidad.
        var odontologos = await paciente.GetFromJsonAsync<JsonElement>("/api/portal/odontologos");
        Assert.Contains(odontologos.EnumerateArray(), o => o.GetProperty("id").GetInt32() == odontologoId);
        var disponibilidad = await paciente.GetFromJsonAsync<JsonElement>(
            $"/api/portal/odontologos/{odontologoId}/disponibilidad?desde={dia:yyyy-MM-dd}&dias=1");
        var franjas = Assert.Single(disponibilidad.EnumerateArray()).GetProperty("franjas");
        Assert.Equal(4, franjas.GetArrayLength());

        // 2. Reserva: el turno queda para su ficha y con origen Web; la franja deja de ofrecerse.
        var reserva = await paciente.PostAsJsonAsync("/api/portal/turnos", new
        {
            odontologoId, fecha = dia.ToString("yyyy-MM-dd"), horaInicio = "14:00", motivo = "Control anual",
        });
        Assert.Equal(HttpStatusCode.Created, reserva.StatusCode);
        var turno = await reserva.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Web", turno.GetProperty("origen").GetString());
        var despues = await paciente.GetFromJsonAsync<JsonElement>(
            $"/api/portal/odontologos/{odontologoId}/disponibilidad?desde={dia:yyyy-MM-dd}&dias=1");
        Assert.DoesNotContain(despues[0].GetProperty("franjas").EnumerateArray(),
            f => f.GetProperty("horaInicio").GetString() == "14:00");

        // 3. Otro paciente no puede tomar la misma franja.
        var otro = await NuevoPacienteAsync("44000102");
        var duplicada = await otro.PostAsJsonAsync("/api/portal/turnos", new
        {
            odontologoId, fecha = dia.ToString("yyyy-MM-dd"), horaInicio = "14:00",
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);

        // 4. Mis turnos: el reservado figura como próximo y cancelable.
        var mios = await paciente.GetFromJsonAsync<JsonElement>("/api/portal/turnos");
        var mio = Assert.Single(mios.EnumerateArray());
        Assert.True(mio.GetProperty("esProximo").GetBoolean());
        Assert.True(mio.GetProperty("puedeCancelar").GetBoolean());
        Assert.False(string.IsNullOrEmpty(mio.GetProperty("odontologo").GetString()));

        // 5. Un paciente no cancela turnos ajenos; el titular sí.
        var turnoId = turno.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Forbidden,
            (await otro.PostAsJsonAsync($"/api/portal/turnos/{turnoId}/cancelar", new { })).StatusCode);
        var cancelado = await paciente.PostAsJsonAsync($"/api/portal/turnos/{turnoId}/cancelar", new { motivo = "Viaje" });
        Assert.Equal("Cancelado", (await cancelado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("estado").GetString());
    }
}
