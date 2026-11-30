using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Alta de la cuenta web del paciente, con ficha nueva o vinculando la que tiene la clínica.</summary>
[Collection(ApiFixture.Coleccion)]
public class RegistroPacienteTests
{
    private readonly ApiFixture _api;

    public RegistroPacienteTests(ApiFixture api) => _api = api;

    private static object Registro(string email, string dni, string fechaNacimiento = "1992-03-04", string password = "clave2026") =>
        new { email, password, nombre = "Paula", apellido = "Suárez", dni, telefono = "3815550101", fechaNacimiento };

    [Fact]
    public async Task Registro_CuandoNoHayFicha_EntoncesCreaLaCuentaYDevuelveLaSesionDelPaciente()
    {
        var anonimo = _api.ClienteAnonimo();

        var respuesta = await anonimo.PostAsJsonAsync("/api/auth/registro", Registro("paula.suarez@correo.test", "43000101"));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var usuario = cuerpo.GetProperty("usuario");
        Assert.Equal("Paciente", Assert.Single(usuario.GetProperty("roles").EnumerateArray()).GetString());
        Assert.True(usuario.GetProperty("pacienteId").GetInt32() > 0);

        // El token sirve para operar como paciente.
        var cliente = _api.ClienteAnonimo();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", cuerpo.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/auth/me")).StatusCode);

        var otraVez = await anonimo.PostAsJsonAsync("/api/auth/registro", Registro("otro@correo.test", "43000101"));
        Assert.Equal(HttpStatusCode.BadRequest, otraVez.StatusCode);
    }

    [Fact]
    public async Task Registro_CuandoLaClinicaYaTieneLaFicha_EntoncesLaVinculaSoloSiLaFechaCoincide()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Paula", apellido = "Suárez", dni = "43000102", telefono = "3815550102", fechaNacimiento = "1992-03-04",
        });
        alta.EnsureSuccessStatusCode();
        var fichaId = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var anonimo = _api.ClienteAnonimo();

        var rechazado = await anonimo.PostAsJsonAsync("/api/auth/registro",
            Registro("paula2@correo.test", "43000102", fechaNacimiento: "1992-03-05"));
        Assert.Equal(HttpStatusCode.BadRequest, rechazado.StatusCode);
        Assert.Contains("Acercate a recepción", await rechazado.Content.ReadAsStringAsync());

        var vinculado = await anonimo.PostAsJsonAsync("/api/auth/registro", Registro("paula2@correo.test", "43000102"));
        Assert.Equal(HttpStatusCode.Created, vinculado.StatusCode);
        var pacienteId = (await vinculado.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("usuario").GetProperty("pacienteId").GetInt32();
        Assert.Equal(fichaId, pacienteId);

        var ficha = await secretaria.GetFromJsonAsync<JsonElement>($"/api/pacientes/{fichaId}");
        Assert.True(ficha.GetProperty("tieneCuentaWeb").GetBoolean());
    }

    [Fact]
    public async Task Registro_CuandoElEmailYaExisteOLaContrasenaEsDebil_EntoncesResponde400()
    {
        var anonimo = _api.ClienteAnonimo();

        var emailUsado = await anonimo.PostAsJsonAsync("/api/auth/registro",
            Registro(UsuariosDePrueba.Email(Rol.Secretaria), "43000103"));
        var debil = await anonimo.PostAsJsonAsync("/api/auth/registro",
            Registro("debil@correo.test", "43000104", password: "12345678"));

        Assert.Equal(HttpStatusCode.BadRequest, emailUsado.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, debil.StatusCode);
        Assert.Contains("letras y números", await debil.Content.ReadAsStringAsync());
    }
}
