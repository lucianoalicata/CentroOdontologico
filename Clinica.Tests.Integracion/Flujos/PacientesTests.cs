using System.Net;
using System.Net.Http.Json;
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

    private sealed record Pagina(List<PacienteItem> Items, int PageSize);
    private sealed record PacienteItem(int Id, string Dni);
}
