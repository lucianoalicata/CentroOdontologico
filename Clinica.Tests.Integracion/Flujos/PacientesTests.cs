using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

[Collection(ApiFixture.Coleccion)]
public class PacientesTests
{
    private readonly ApiFixture _api;

    public PacientesTests(ApiFixture api) => _api = api;

    private static object Alta(string dni, string nombre = "Lucía", string apellido = "Fernández",
        string telefono = "381 444-5566", string? domicilio = null) =>
        new { nombre, apellido, dni, telefono, fechaNacimiento = "1995-04-12", domicilio };

    [Fact]
    public async Task Registrar_CuandoUnTextoSuperaElLargoDeLaColumna_EntoncesResponde400YNo500()
    {
        var cliente = await _api.ClienteComoAsync(Rol.Secretaria);

        var respuesta = await cliente.PostAsJsonAsync("/api/pacientes", Alta("41000001", domicilio: new string('x', 201)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("Domicilio", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Buscar_CuandoSeBuscaPorApellidoYNombreOPorTelefono_EntoncesEncuentraAlPaciente()
    {
        var cliente = await _api.ClienteComoAsync(Rol.Secretaria);
        (await cliente.PostAsJsonAsync("/api/pacientes",
            Alta("41000002", nombre: "Ramiro", apellido: "Quiroga", telefono: "381 555-9911"))).EnsureSuccessStatusCode();

        foreach (var filtro in new[] { "Quiroga Ramiro", "ramiro quiroga", "5559911", "381-555-9911" })
        {
            var pagina = await cliente.GetFromJsonAsync<Pagina>($"/api/pacientes?filtro={Uri.EscapeDataString(filtro)}");
            Assert.Contains(pagina!.Items, p => p.Dni == "41000002");
        }
    }

    [Fact]
    public async Task Buscar_CuandoSePideUnPageSizeEnorme_EntoncesLoLimitaA50()
    {
        var cliente = await _api.ClienteComoAsync(Rol.Secretaria);

        var pagina = await cliente.GetFromJsonAsync<Pagina>("/api/pacientes?pageIndex=1&pageSize=1000");

        Assert.Equal(50, pagina!.PageSize);
    }

    [Fact]
    public async Task Registrar_CuandoLaFechaDeNacimientoEsFutura_EntoncesResponde400()
    {
        var cliente = await _api.ClienteComoAsync(Rol.Secretaria);
        var manana = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2).ToString("yyyy-MM-dd");

        var respuesta = await cliente.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Futuro", apellido = "Paciente", dni = "41000010", telefono = "3810000000", fechaNacimiento = manana,
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("no puede ser futura", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Baja_CuandoTieneUnTurnoPendiente_EntoncesSeRechazaHastaCancelarloYLuegoSePuedeReactivar()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", Alta("41000011", nombre: "Bruno", apellido: "Ledesma"));
        alta.EnsureSuccessStatusCode();
        var pacienteId = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // Un entre-turno de hoy vinculado al paciente queda pendiente en la agenda.
        var entreTurno = await secretaria.PostAsJsonAsync("/api/turnos/entre-turnos", new
        {
            odontologoId, fecha = HoyEnClinica(), nombre = "Bruno Ledesma", telefono = "3816001111", motivo = "Control",
        });
        entreTurno.EnsureSuccessStatusCode();
        var turnoId = (await entreTurno.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("turno").GetProperty("id").GetInt32();
        (await secretaria.PostAsJsonAsync($"/api/turnos/{turnoId}/vincular-paciente", new { pacienteId })).EnsureSuccessStatusCode();

        var rechazada = await secretaria.DeleteAsync($"/api/pacientes/{pacienteId}");
        Assert.Equal(HttpStatusCode.BadRequest, rechazada.StatusCode);
        Assert.Contains("turno pendiente", await rechazada.Content.ReadAsStringAsync());

        (await secretaria.PostAsJsonAsync($"/api/turnos/{turnoId}/cancelar", new { motivo = "Se muda de ciudad" }))
            .EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await secretaria.DeleteAsync($"/api/pacientes/{pacienteId}")).StatusCode);

        // Dado de baja: no aparece entre los activos y sí entre los inactivos.
        var activos = await secretaria.GetFromJsonAsync<Pagina>("/api/pacientes?filtro=41000011");
        Assert.DoesNotContain(activos!.Items, p => p.Id == pacienteId);
        var inactivos = await secretaria.GetFromJsonAsync<Pagina>("/api/pacientes?filtro=41000011&inactivos=true");
        var inactivo = Assert.Single(inactivos!.Items, p => p.Id == pacienteId);
        Assert.False(inactivo.Activo);
        Assert.NotNull(inactivo.FechaBaja);

        var reactivado = await secretaria.PatchAsync($"/api/pacientes/{pacienteId}/reactivar", null);
        Assert.Equal(HttpStatusCode.OK, reactivado.StatusCode);
        var otraVez = await secretaria.GetFromJsonAsync<Pagina>("/api/pacientes?filtro=41000011");
        Assert.Contains(otraVez!.Items, p => p.Id == pacienteId && p.Activo);
    }

    /// <summary>Fecha de hoy en la zona horaria de la clínica (la misma que usa RelojClinica).</summary>
    private static string HoyEnClinica()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona)).ToString("yyyy-MM-dd");
    }

    private sealed record Pagina(List<PacienteItem> Items, int PageSize);
    private sealed record PacienteItem(int Id, string Dni, bool Activo = true, DateTime? FechaBaja = null);
}
