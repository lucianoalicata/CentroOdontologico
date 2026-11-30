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
    private async Task<HttpClient> NuevoPacienteAsync(string dni) => (await NuevoPacienteConIdAsync(dni)).Cliente;

    private async Task<(HttpClient Cliente, int PacienteId)> NuevoPacienteConIdAsync(string dni)
    {
        var registro = await _api.ClienteAnonimo().PostAsJsonAsync("/api/auth/registro", new
        {
            email = $"portal{dni}@correo.test", password = "clave2026", nombre = "Portal", apellido = "Paciente",
            dni, telefono = "3815550200", fechaNacimiento = "1988-07-01",
        });
        registro.EnsureSuccessStatusCode();
        var sesion = await registro.Content.ReadFromJsonAsync<JsonElement>();
        var cliente = _api.ClienteAnonimo();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sesion.GetProperty("token").GetString());
        return (cliente, sesion.GetProperty("usuario").GetProperty("pacienteId").GetInt32());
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

    [Fact]
    public async Task Portal_CuandoElPacienteConsultaSuSalud_EntoncesVeSoloLoSuyoEnModoLectura()
    {
        var secretaria = await _api.ClienteComoAsync(Rol.Secretaria);
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var (paciente, pacienteId) = await NuevoPacienteConIdAsync("44000201");

        // Antes de cualquier atención: todo vacío y el odontograma no se crea.
        Assert.Empty((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/atenciones")).EnumerateArray());
        var sinOdontograma = await paciente.GetAsync("/api/portal/odontograma");
        Assert.Equal(HttpStatusCode.NoContent, sinOdontograma.StatusCode);

        // La clínica registra una atención, el odontograma, un cargo y la obra social.
        var entrada = await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas",
            new { pacienteId, comentario = "Control y limpieza" });
        entrada.EnsureSuccessStatusCode();
        (await odontologo.GetAsync($"/api/odontograma/pacientes/{pacienteId}")).EnsureSuccessStatusCode();
        var condiciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/odontograma/condiciones");
        var caries = condiciones.EnumerateArray().Single(c => c.GetProperty("codigo").GetString() == "CAR").GetProperty("id").GetInt32();
        (await odontologo.PostAsJsonAsync($"/api/odontograma/pacientes/{pacienteId}/piezas/estados", new
        {
            tipoOdontograma = "Inicial", codigoFdi = 26, condicionDentalId = caries, etapa = "Existente", superficie = "Oclusal",
        })).EnsureSuccessStatusCode();
        var cargo = await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/cargos", new { concepto = "Consulta", importe = 15000 });
        cargo.EnsureSuccessStatusCode();
        var cargoId = (await cargo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var obras = await secretaria.GetFromJsonAsync<JsonElement>("/api/obras-sociales");
        var osde = obras.EnumerateArray().Single(o => o.GetProperty("codigo").GetString() == "OSDE").GetProperty("id").GetInt32();
        (await secretaria.PostAsJsonAsync($"/api/pacientes/{pacienteId}/afiliaciones",
            new { obraSocialId = osde, numeroAfiliado = "61234561" })).EnsureSuccessStatusCode();

        // El paciente lo ve desde el portal.
        var atencion = Assert.Single((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/atenciones")).EnumerateArray());
        Assert.Equal("Control y limpieza", atencion.GetProperty("comentario").GetString());
        Assert.False(string.IsNullOrEmpty(atencion.GetProperty("odontologo").GetString()));

        var odontograma = await paciente.GetFromJsonAsync<JsonElement>("/api/portal/odontograma?tipo=Inicial");
        Assert.Equal(26, Assert.Single(odontograma.GetProperty("piezas").EnumerateArray()).GetProperty("codigoFdi").GetInt32());

        var cuenta = await paciente.GetFromJsonAsync<JsonElement>("/api/portal/cuenta");
        Assert.Equal(15000m, cuenta.GetProperty("cuenta").GetProperty("saldo").GetDecimal());
        Assert.False(cuenta.GetProperty("pagoEnLineaDisponible").GetBoolean());
        var pago = await paciente.PostAsync($"/api/portal/cargos/{cargoId}/pago-en-linea", null);
        Assert.Equal(HttpStatusCode.BadRequest, pago.StatusCode);
        Assert.Contains("todavía no está disponible", await pago.Content.ReadAsStringAsync());

        var cobertura = Assert.Single((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/cobertura")).EnumerateArray());
        Assert.Equal("OSDE", cobertura.GetProperty("obraSocialCodigo").GetString());

        // Otro paciente no ve nada de esto ni puede pagar ese cargo.
        var otro = await NuevoPacienteAsync("44000202");
        Assert.Empty((await otro.GetFromJsonAsync<JsonElement>("/api/portal/atenciones")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await otro.PostAsync($"/api/portal/cargos/{cargoId}/pago-en-linea", null)).StatusCode);
    }
    [Fact]
    public async Task Portal_CuandoElPacienteRevisaSuOdontogramaPasado_EntoncesVeLosCambiosDeCadaAtencion()
    {
        var odontologo = await _api.ClienteComoAsync(Rol.Odontologo);
        var (paciente, pacienteId) = await NuevoPacienteConIdAsync("44000203");

        // Sin odontograma: el historial y los cambios están vacíos y no se crea nada.
        Assert.Empty((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/odontograma/piezas/26/historial")).EnumerateArray());
        Assert.Empty((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/odontograma/cambios-por-atencion")).EnumerateArray());

        // Una atención con un registro en la cara oclusal de la 26 y su observación.
        var entrada = await odontologo.PostAsJsonAsync($"/api/pacientes/{pacienteId}/historia-clinica/entradas",
            new { pacienteId, comentario = "Diagnóstico" });
        entrada.EnsureSuccessStatusCode();
        var entradaId = (await entrada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        (await odontologo.GetAsync($"/api/odontograma/pacientes/{pacienteId}")).EnsureSuccessStatusCode();
        var condiciones = await odontologo.GetFromJsonAsync<JsonElement>("/api/odontograma/condiciones");
        var caries = condiciones.EnumerateArray().Single(c => c.GetProperty("codigo").GetString() == "CAR").GetProperty("id").GetInt32();
        (await odontologo.PostAsJsonAsync($"/api/odontograma/pacientes/{pacienteId}/piezas/estados", new
        {
            tipoOdontograma = "Inicial", codigoFdi = 26, condicionDentalId = caries, etapa = "Existente",
            superficie = "Oclusal", observaciones = "Caries profunda", entradaHistoriaClinicaId = entradaId,
        })).EnsureSuccessStatusCode();

        var grupo = Assert.Single((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/odontograma/cambios-por-atencion")).EnumerateArray());
        Assert.Equal(entradaId, grupo.GetProperty("entradaHistoriaClinicaId").GetInt32());
        var cambio = Assert.Single(grupo.GetProperty("cambios").EnumerateArray());
        Assert.Equal(26, cambio.GetProperty("codigoFdi").GetInt32());
        Assert.Equal("Oclusal", cambio.GetProperty("superficie").GetString());
        Assert.Equal("Existente", cambio.GetProperty("etapa").GetString());
        Assert.Equal("Caries profunda", cambio.GetProperty("observaciones").GetString());

        var historial = Assert.Single((await paciente.GetFromJsonAsync<JsonElement>("/api/portal/odontograma/piezas/26/historial")).EnumerateArray());
        Assert.Equal("Caries profunda", historial.GetProperty("observaciones").GetString());

        // Vista a una fecha: ayer todavía no había registros; hoy sí. Una fecha futura se rechaza.
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));
        var ayer = await paciente.GetFromJsonAsync<JsonElement>($"/api/portal/odontograma?tipo=Inicial&hasta={hoy.AddDays(-1):yyyy-MM-dd}");
        Assert.Empty(ayer.GetProperty("piezas").EnumerateArray());
        Assert.False(ayer.GetProperty("admiteRegistros").GetBoolean());
        var alDia = await paciente.GetFromJsonAsync<JsonElement>($"/api/portal/odontograma?tipo=Inicial&hasta={hoy:yyyy-MM-dd}");
        Assert.Single(alDia.GetProperty("piezas").EnumerateArray());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await paciente.GetAsync($"/api/portal/odontograma?tipo=Inicial&hasta={hoy.AddDays(2):yyyy-MM-dd}")).StatusCode);

        // Una pieza que no existe en la notación FDI se rechaza; otro paciente no ve estos registros.
        Assert.Equal(HttpStatusCode.BadRequest, (await paciente.GetAsync("/api/portal/odontograma/piezas/19/historial")).StatusCode);
        var otro = await NuevoPacienteAsync("44000204");
        Assert.Empty((await otro.GetFromJsonAsync<JsonElement>("/api/portal/odontograma/piezas/26/historial")).EnumerateArray());
        Assert.Empty((await otro.GetFromJsonAsync<JsonElement>("/api/portal/odontograma/cambios-por-atencion")).EnumerateArray());
    }

    [Fact]
    public async Task MisDatos_CuandoElPacienteCambiaContactoYContrasena_EntoncesPuedeIngresarConLosDatosNuevos()
    {
        var paciente = await NuevoPacienteAsync("44000205");
        var anonimo = _api.ClienteAnonimo();

        var datos = await paciente.GetFromJsonAsync<JsonElement>("/api/portal/mis-datos");
        Assert.Equal("44000205", datos.GetProperty("dni").GetString());
        Assert.Equal("portal44000205@correo.test", datos.GetProperty("email").GetString());

        // El teléfono se cambia sin contraseña; el email la exige.
        var telefono = await paciente.PutAsJsonAsync("/api/portal/mis-datos/contacto",
            new { telefono = "3819990000", email = "portal44000205@correo.test" });
        Assert.Equal("3819990000", (await telefono.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("telefono").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await paciente.PutAsJsonAsync("/api/portal/mis-datos/contacto",
            new { telefono = "3819990000", email = "nuevo44000205@correo.test" })).StatusCode);
        (await paciente.PutAsJsonAsync("/api/portal/mis-datos/contacto",
            new { telefono = "3819990000", email = "nuevo44000205@correo.test", passwordActual = "clave2026" })).EnsureSuccessStatusCode();

        // Contraseña: la actual incorrecta o una nueva débil se rechazan.
        Assert.Equal(HttpStatusCode.BadRequest, (await paciente.PostAsJsonAsync("/api/portal/mis-datos/contrasena",
            new { passwordActual = "otra2026", passwordNueva = "nueva2027" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await paciente.PostAsJsonAsync("/api/portal/mis-datos/contrasena",
            new { passwordActual = "clave2026", passwordNueva = "corta" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await paciente.PostAsJsonAsync("/api/portal/mis-datos/contrasena",
            new { passwordActual = "clave2026", passwordNueva = "nueva2027" })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.PostAsJsonAsync("/api/auth/login",
            new { email = "nuevo44000205@correo.test", password = "clave2026" })).StatusCode);
        (await anonimo.PostAsJsonAsync("/api/auth/login",
            new { email = "nuevo44000205@correo.test", password = "nueva2027" })).EnsureSuccessStatusCode();
    }
}
