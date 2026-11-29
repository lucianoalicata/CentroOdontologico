using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;
using static Clinica.Tests.Integracion.Flujos.ObrasSocialesTests;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>Atención con cobertura, cuotas, pagos y presupuesto aceptado, de punta a punta.</summary>
[Collection(ApiFixture.Coleccion)]
public class CuentaCorrienteTests
{
    private readonly ApiFixture _api;

    public CuentaCorrienteTests(ApiFixture api) => _api = api;

    private static string Fecha(int dias) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)).AddDays(dias).ToString("yyyy-MM-dd");

    [Fact]
    public async Task Atencion_CuandoSeFacturaConCoberturaYSePagaEnCuotas_EntoncesLaCuentaQuedaAlDia()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync(secretaria, "41000400");

        // Afiliación a OSDE (80 %) verificada como activa.
        var afiliacion = await Json(await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/afiliaciones",
            new { obraSocialId = await ObraSocialIdAsync(secretaria, "OSDE"), numeroAfiliado = "61234561" }));
        var afiliacionId = afiliacion.GetProperty("id").GetInt32();
        await Json(await secretaria.PostAsync($"/api/afiliaciones/{afiliacionId}/verificar", null));

        // El odontólogo registra una atención con una prestación del catálogo.
        var prestaciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/prestaciones");
        var prestacion = prestaciones[0];
        var entrada = await Json(await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas",
            new { pacienteId, comentario = "Dato clínico reservado", prestaciones = new[] { new { prestacionId = prestacion.GetProperty("id").GetInt32(), cantidad = 2 } } }));
        var entradaId = entrada.GetProperty("id").GetInt32();
        var total = prestacion.GetProperty("precioParticular").GetDecimal() * 2;

        // La secretaría ve la atención pendiente, sin el comentario clínico.
        var pendientes = await secretaria.GetStringAsync($"/api/pacientes/{pacienteId}/atenciones-pendientes");
        Assert.Contains(entradaId.ToString(), pendientes);
        Assert.DoesNotContain("Dato clínico reservado", pendientes);

        // Factura con cobertura: el paciente paga el 20 %.
        var cargo = await Json(await secretaria.PostAsJsonAsync("/api/cargos/atencion", new { entradaId, afiliacionId }));
        var cargoId = cargo.GetProperty("id").GetInt32();
        var montoPaciente = cargo.GetProperty("montoPaciente").GetDecimal();
        Assert.Equal(Math.Round(total * 0.2m, 2), montoPaciente);
        Assert.Equal("OSDE", cargo.GetProperty("obraSocialNombre").GetString());

        // No se factura dos veces la misma atención.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await secretaria.PostAsJsonAsync("/api/cargos/atencion", new { entradaId })).StatusCode);

        // El odontólogo no registra cobros.
        Assert.Equal(HttpStatusCode.Forbidden, (await odontologo.PostAsJsonAsync($"/api/cargos/{cargoId}/pagos",
            new { monto = 1, medio = "Efectivo" })).StatusCode);

        // Dos cuotas y dos pagos.
        var financiado = await Json(await secretaria.PostAsJsonAsync($"/api/cargos/{cargoId}/cuotas",
            new { cantidad = 2, primerVencimiento = Fecha(5) }));
        var cuotas = financiado.GetProperty("cuotas");
        Assert.Equal(2, cuotas.GetArrayLength());

        await Json(await secretaria.PostAsJsonAsync($"/api/cargos/{cargoId}/pagos",
            new { monto = cuotas[0].GetProperty("monto").GetDecimal(), medio = "Efectivo" }));
        var saldado = await Json(await secretaria.PostAsJsonAsync($"/api/cargos/{cargoId}/pagos",
            new { monto = cuotas[1].GetProperty("monto").GetDecimal(), medio = "Transferencia" }));
        Assert.True(saldado.GetProperty("estaSaldado").GetBoolean());

        var cuenta = await secretaria.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacienteId}/cuenta-corriente");
        Assert.Equal(montoPaciente, cuenta.GetProperty("totalPagado").GetDecimal());
        Assert.Equal(0m, cuenta.GetProperty("saldo").GetDecimal());
    }

    [Fact]
    public async Task Presupuesto_CuandoElPacienteLoAcepta_EntoncesGeneraElCargoParticularConCuotas()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var pacienteId = await CrearPacienteAsync(secretaria, "41000401");
        var prestaciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/prestaciones");

        var presupuesto = await Json(await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/presupuestos", new
        {
            items = new[] { new { prestacionId = prestaciones[0].GetProperty("id").GetInt32(), cantidad = 1, piezaDental = 16 } },
            observaciones = "Rehabilitación",
        }));
        Assert.Equal("Pendiente", presupuesto.GetProperty("estado").GetString());

        // La secretaría no arma presupuestos.
        Assert.Equal(HttpStatusCode.Forbidden, (await secretaria.PostAsJsonAsync(
            $"/api/pacientes/{pacienteId}/presupuestos", new { items = Array.Empty<object>() })).StatusCode);

        var cargo = await Json(await secretaria.PostAsJsonAsync(
            $"/api/presupuestos/{presupuesto.GetProperty("id").GetInt32()}/aceptar",
            new { cuotas = 3, primerVencimiento = Fecha(10) }));

        Assert.Equal("Presupuesto", cargo.GetProperty("origen").GetString());
        Assert.Equal(3, cargo.GetProperty("cuotas").GetArrayLength());
        Assert.Equal(presupuesto.GetProperty("total").GetDecimal(), cargo.GetProperty("montoPaciente").GetDecimal());

        var lista = await secretaria.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacienteId}/presupuestos");
        Assert.Equal("Aceptado", lista[0].GetProperty("estado").GetString());
    }
}
