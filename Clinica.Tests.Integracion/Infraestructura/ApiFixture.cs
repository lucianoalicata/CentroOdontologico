using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MySql;

namespace Clinica.Tests.Integracion.Infraestructura;

/// <summary>
/// Levanta un MySQL 8 descartable y la API completa sobre él, una sola vez para todas las
/// pruebas de la colección. Al arrancar, la API aplica las migraciones y carga los datos de prueba.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string Password = "Integracion123!";
    public const string Coleccion = "API";

    private readonly MySqlContainer _mysql = new MySqlBuilder("mysql:8.0")
        .WithDatabase("sigo_integracion")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    private readonly Dictionary<string, string> _tokens = new();
    private readonly string _rutaAdjuntos = Path.Combine(Path.GetTempPath(), $"sigo-adjuntos-{Guid.NewGuid():N}");

    public SigoApiFactory Factory { get; private set; } = null!;
    public string CadenaConexion => _mysql.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _mysql.StartAsync();
        Factory = new SigoApiFactory(_mysql.GetConnectionString(), _rutaAdjuntos);
        // Fuerza el arranque (migraciones y seeders) antes de la primera prueba.
        _ = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _mysql.DisposeAsync();
        if (Directory.Exists(_rutaAdjuntos))
            Directory.Delete(_rutaAdjuntos, recursive: true);
    }

    public HttpClient ClienteAnonimo() => Factory.CreateClient();

    /// <summary>Cliente autenticado con uno de los usuarios del seeder de desarrollo.</summary>
    public async Task<HttpClient> ClienteComoAsync(Rol rol)
    {
        var email = UsuariosDePrueba.Email(rol);
        if (!_tokens.TryGetValue(email, out var token))
        {
            var respuesta = await Factory.CreateClient()
                .PostAsJsonAsync("/api/auth/login", new { email, password = Password });
            respuesta.EnsureSuccessStatusCode();
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<LoginRespuesta>();
            token = cuerpo!.Token;
            _tokens[email] = token;
        }

        var cliente = Factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private int? _odontologoId;

    /// <summary>Id de perfil del odontólogo que crea el seeder.</summary>
    public async Task<int> OdontologoDePruebaIdAsync()
    {
        if (_odontologoId is null)
        {
            var cliente = await ClienteComoAsync(Rol.Secretaria);
            var odontologos = await cliente.GetFromJsonAsync<List<IdDto>>("/api/odontologos");
            _odontologoId = odontologos!.Single().Id;
        }
        return _odontologoId.Value;
    }

    private sealed record LoginRespuesta(string Token);
    private sealed record IdDto(int Id);
}

public sealed class SigoApiFactory : WebApplicationFactory<Program>
{
    private readonly string _cadenaConexion;
    private readonly string _rutaAdjuntos;

    public SigoApiFactory(string cadenaConexion, string rutaAdjuntos)
    {
        _cadenaConexion = cadenaConexion;
        _rutaAdjuntos = rutaAdjuntos;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EntornosClinica.Integracion);
        builder.UseSetting("ConnectionStrings:DefaultConnection", _cadenaConexion);
        builder.UseSetting("Jwt:SecretKey", "clave-solo-para-pruebas-de-integracion-0123456789");
        builder.UseSetting("Seed:Password", ApiFixture.Password);
        builder.UseSetting("Almacenamiento:RutaBase", _rutaAdjuntos);
        // Las pruebas inician sesión y registran pacientes muchas veces desde la misma "IP":
        // se amplía el límite; LimiteIntentosTests lo prueba con una instancia de límite bajo.
        builder.UseSetting("LimiteIntentos:Login:Permitidos", "10000");
        builder.UseSetting("LimiteIntentos:Registro:Permitidos", "10000");
    }
}

[CollectionDefinition(ApiFixture.Coleccion)]
public sealed class ColeccionApi : ICollectionFixture<ApiFixture>;

public enum Rol
{
    Administrador,
    Secretaria,
    Odontologo,
    Paciente,
}

public static class UsuariosDePrueba
{
    public static string Email(Rol rol) => rol switch
    {
        Rol.Administrador => "admin@clinica.test",
        Rol.Secretaria => "secretaria@clinica.test",
        Rol.Odontologo => "odontologo@clinica.test",
        _ => "paciente@clinica.test",
    };
}
