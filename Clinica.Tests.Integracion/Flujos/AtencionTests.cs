using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Flujos;

/// <summary>
/// Atención de punta a punta: entre-turno sin ficha, vincular, iniciar, registrar la entrada
/// vinculada al turno, cargar el odontograma vinculado a la entrada y finalizar.
/// </summary>
[Collection(ApiFixture.Coleccion)]
public class AtencionTests
{
    private readonly ApiFixture _api;

    public AtencionTests(ApiFixture api) => _api = api;

    /// <summary>Fecha de hoy en la zona horaria de la clínica (la misma que usa RelojClinica).</summary>
    private static string HoyEnClinica()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona)).ToString("yyyy-MM-dd");
    }

    [Fact]
    public async Task Atencion_CuandoSeRecorreElFlujoCompleto_EntoncesQuedaRegistradaYVinculadaAlTurno()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();

        // Paciente propio de la prueba, para no depender de otros escenarios.
        var alta = await secretaria.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Elena", apellido = "Ibarra", dni = "41000100", telefono = "3816001100", fechaNacimiento = "1980-02-01",
        });
        alta.EnsureSuccessStatusCode();
        var pacienteId = (await Json(alta)).GetProperty("id").GetInt32();

        // 1. La secretaría registra un entre-turno con datos provisorios.
        var entreTurno = await secretaria.PostAsJsonAsync("/api/turnos/entre-turnos", new
        {
            odontologoId, fecha = HoyEnClinica(), nombre = "Elena Ibarra", telefono = "3816001100", motivo = "Dolor",
        });
        Assert.Equal(HttpStatusCode.Created, entreTurno.StatusCode);
        var turnoId = (await Json(entreTurno)).GetProperty("turno").GetProperty("id").GetInt32();

        // 2. Sin ficha vinculada no se puede iniciar.
        Assert.Equal(HttpStatusCode.BadRequest, (await odontologo.PostAsync($"/api/turnos/{turnoId}/iniciar", null)).StatusCode);

        // 3. Vincular la ficha e iniciar.
        (await odontologo.PostAsJsonAsync($"/api/turnos/{turnoId}/vincular-paciente", new { pacienteId })).EnsureSuccessStatusCode();
        var iniciado = await odontologo.PostAsync($"/api/turnos/{turnoId}/iniciar", null);
        Assert.Equal("EnCurso", (await Json(iniciado)).GetProperty("estado").GetString());

        // 4. Registrar la entrada vinculada al turno.
        var prestaciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/prestaciones");
        var prestacionId = prestaciones[0].GetProperty("id").GetInt32();
        var entrada = await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas", new
        {
            pacienteId, comentario = "Atención de prueba", turnoId, prestaciones = new[] { new { prestacionId } },
        });
        Assert.Equal(HttpStatusCode.Created, entrada.StatusCode);
        var cuerpoEntrada = await Json(entrada);
        Assert.Equal(turnoId, cuerpoEntrada.GetProperty("turnoId").GetInt32());
        var entradaId = cuerpoEntrada.GetProperty("id").GetInt32();

        // 5. Cargar el odontograma vinculado a la entrada, con el id de condición tomado del catálogo.
        //    El evolutivo se habilita al cerrar el inicial (que se crea al consultarlo por primera vez).
        (await odontologo.GetAsync($"/api/odontograma/pacientes/{pacienteId}")).EnsureSuccessStatusCode();
        (await odontologo.PostAsync($"/api/odontograma/pacientes/{pacienteId}/inicial/cerrar", null)).EnsureSuccessStatusCode();
        var condiciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/odontograma/condiciones");
        var caries = condiciones.EnumerateArray().Single(c => c.GetProperty("codigo").GetString() == "CAR");
        var estado = await odontologo.PostAsJsonAsync($"/api/odontograma/pacientes/{pacienteId}/piezas/estados", new
        {
            pacienteId, tipoOdontograma = "Evolutivo", codigoFdi = 16, condicionDentalId = caries.GetProperty("id").GetInt32(),
            etapa = "Realizado", superficie = "Oclusal", entradaHistoriaClinicaId = entradaId,
        });
        Assert.Equal(HttpStatusCode.OK, estado.StatusCode);

        // 6. Finalizar: después no se pueden registrar más entradas en ese turno.
        var finalizado = await odontologo.PostAsync($"/api/turnos/{turnoId}/finalizar", null);
        Assert.Equal("Finalizado", (await Json(finalizado)).GetProperty("estado").GetString());
        var tardia = await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas",
            new { pacienteId, comentario = "Tarde", turnoId });
        Assert.Equal(HttpStatusCode.BadRequest, tardia.StatusCode);
    }

    [Fact]
    public async Task Odontograma_CuandoLaEntradaEsDeOtroPaciente_EntoncesResponde400()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var a = await CrearPacienteAsync(secretaria, "41000201");
        var b = await CrearPacienteAsync(secretaria, "41000202");

        var entrada = await odontologo.PostAsJsonAsync($"/api/pacientes/{a}/historia-clinica/entradas",
            new { pacienteId = a, comentario = "Control" });
        var entradaId = (await Json(entrada)).GetProperty("id").GetInt32();
        var condiciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/odontograma/condiciones");

        var respuesta = await odontologo.PostAsJsonAsync($"/api/odontograma/pacientes/{b}/piezas/estados", new
        {
            pacienteId = b, tipoOdontograma = "Inicial", codigoFdi = 11,
            condicionDentalId = condiciones[0].GetProperty("id").GetInt32(), etapa = "Existente",
            entradaHistoriaClinicaId = entradaId,
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    private static async Task<int> CrearPacienteAsync(HttpClient cliente, string dni)
    {
        var alta = await cliente.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Prueba", apellido = "Odontograma", dni, telefono = "3810000000", fechaNacimiento = "1990-01-01",
        });
        alta.EnsureSuccessStatusCode();
        return (await Json(alta)).GetProperty("id").GetInt32();
    }

    private static async Task<JsonElement> Json(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();
}
