using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;
using Microsoft.AspNetCore.Hosting;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Límite de intentos en el inicio de sesión y el registro (por IP, ventana fija).</summary>
[Collection(ApiFixture.Coleccion)]
public class LimiteIntentosTests
{
    private readonly ApiFixture _api;

    public LimiteIntentosTests(ApiFixture api) => _api = api;

    [Fact]
    public async Task Login_CuandoSeSuperanLosIntentos_EntoncesResponde429ConRetryAfter()
    {
        await using var limitada = _api.Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("LimiteIntentos:Login:Permitidos", "3");
            b.UseSetting("LimiteIntentos:Login:VentanaSegundos", "600");
        });
        var cliente = limitada.CreateClient();
        var credenciales = new { email = "admin@clinica.test", password = "incorrecta1" };

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/auth/login", credenciales)).StatusCode);

        // El cuarto intento se rechaza aunque la contraseña sea la correcta.
        var bloqueado = await cliente.PostAsJsonAsync("/api/auth/login", new { email = "admin@clinica.test", password = ApiFixture.Password });
        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueado.StatusCode);
        Assert.True(bloqueado.Headers.RetryAfter is not null);
        var problema = await bloqueado.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("demasiados intentos", problema.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Registro_CuandoSeSuperanLosIntentos_EntoncesResponde429()
    {
        await using var limitada = _api.Factory.WithWebHostBuilder(b =>
            b.UseSetting("LimiteIntentos:Registro:Permitidos", "1"));
        var cliente = limitada.CreateClient();
        var registro = new { email = "sin-datos@correo.test", password = "corta" };

        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync("/api/auth/registro", registro)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await cliente.PostAsJsonAsync("/api/auth/registro", registro)).StatusCode);
    }
}
