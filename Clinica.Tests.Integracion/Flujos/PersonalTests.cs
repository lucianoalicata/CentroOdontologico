using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Gestión del personal por el administrador: alta, restablecimiento de contraseña, baja y reactivación.</summary>
[Collection(ApiFixture.Coleccion)]
public class PersonalTests
{
    private readonly ApiFixture _api;

    public PersonalTests(ApiFixture api) => _api = api;

    private async Task<HttpStatusCode> LoginAsync(string email, string password) =>
        (await _api.ClienteAnonimo().PostAsJsonAsync("/api/auth/login", new { email, password })).StatusCode;

    [Fact]
    public async Task Personal_CuandoElAdministradorGestionaUnOdontologo_EntoncesControlaSuAcceso()
    {
        var admin = await _api.ClienteComoAsync(Rol.Administrador);
        const string email = "personal.odontologo@clinica.test";

        var alta = await admin.PostAsJsonAsync("/api/personal/odontologos", new
        {
            nombre = "Laura", apellido = "Gómez", email, password = "clave2026", matricula = "MP-PERS-1", especialidad = "Ortodoncia",
        });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var creado = await alta.Content.ReadFromJsonAsync<JsonElement>();
        var usuarioId = creado.GetProperty("usuarioId").GetInt32();
        var odontologoId = creado.GetProperty("odontologoId").GetInt32();
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(email, "clave2026"));

        // Matrícula repetida: se rechaza.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/personal/odontologos", new
        {
            nombre = "Otra", apellido = "Persona", email = "otra.pers@clinica.test", password = "clave2026", matricula = "MP-PERS-1", especialidad = "General",
        })).StatusCode);

        // Contraseña provisoria.
        (await admin.PostAsJsonAsync($"/api/personal/{usuarioId}/restablecer-contrasena", new { passwordNueva = "provisoria9" }))
            .EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(email, "clave2026"));
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(email, "provisoria9"));

        // Baja: deja de ingresar y de figurar entre los odontólogos activos; la reactivación lo devuelve.
        (await admin.PostAsync($"/api/personal/{usuarioId}/baja", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(email, "provisoria9"));
        var activos = await admin.GetFromJsonAsync<JsonElement>("/api/odontologos");
        Assert.DoesNotContain(activos.EnumerateArray(), o => o.GetProperty("id").GetInt32() == odontologoId);
        var bajas = await admin.GetFromJsonAsync<JsonElement>("/api/personal?inactivos=true");
        Assert.Contains(bajas.EnumerateArray(), p => p.GetProperty("usuarioId").GetInt32() == usuarioId);

        (await admin.PostAsync($"/api/personal/{usuarioId}/reactivar", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(email, "provisoria9"));
    }

    [Fact]
    public async Task Personal_CuandoElOdontologoTieneTurnosPendientes_EntoncesNoSeDaDeBaja()
    {
        var admin = await _api.ClienteComoAsync(Rol.Administrador);
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var alta = await admin.PostAsJsonAsync("/api/personal/odontologos", new
        {
            nombre = "Mario", apellido = "Pendiente", email = "personal.pendiente@clinica.test", password = "clave2026",
            matricula = "MP-PERS-2", especialidad = "General",
        });
        var creado = await alta.Content.ReadFromJsonAsync<JsonElement>();
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona)).ToString("yyyy-MM-dd");
        (await secretaria.PostAsJsonAsync("/api/turnos/entre-turnos", new
        {
            odontologoId = creado.GetProperty("odontologoId").GetInt32(), fecha = hoy,
            nombre = "Paciente Provisorio", telefono = "3815550600", motivo = "Control",
        })).EnsureSuccessStatusCode();

        var baja = await admin.PostAsync($"/api/personal/{creado.GetProperty("usuarioId").GetInt32()}/baja", null);

        Assert.Equal(HttpStatusCode.BadRequest, baja.StatusCode);
        Assert.Contains("pendiente", await baja.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DatosClinica_CuandoElAdministradorLosActualiza_EntoncesLosVenTodosLosRoles()
    {
        var admin = await _api.ClienteComoAsync(Rol.Administrador);
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/clinica",
            new { nombre = "Clínica Integración", cuit = "20-12345678-5" })).StatusCode);
        var guardado = await admin.PutAsJsonAsync("/api/clinica", new
        {
            nombre = "Clínica Integración", telefono = "381 444-5555", direccion = "San Martín 100", cuit = "20123456786",
        });
        guardado.EnsureSuccessStatusCode();

        var leidos = await secretaria.GetFromJsonAsync<JsonElement>("/api/clinica");
        Assert.Equal("Clínica Integración", leidos.GetProperty("nombre").GetString());
        Assert.Equal("20-12345678-6", leidos.GetProperty("cuit").GetString());
    }
}
