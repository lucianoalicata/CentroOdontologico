using System.Net;
using System.Net.Http.Json;
using Clinica.Tests.Integracion.Infraestructura;

namespace Clinica.Tests.Integracion.Autorizacion;

/// <summary>
/// Matriz de autorización: para cada endpoint, qué roles pueden usarlo.
/// - Sin token: siempre 401.
/// - Rol no permitido: 403.
/// - Rol permitido: cualquier respuesta que no sea 401 ni 403 (puede ser 200, 400 o 404:
///   lo que se prueba acá es el acceso, no el resultado del caso de uso).
/// Las rutas usan ids inexistentes (999999) en las operaciones que modifican datos, para no
/// alterar los datos de prueba. La documentación de esta matriz está en docs/matriz-autorizacion.md.
/// </summary>
[Collection(ApiFixture.Coleccion)]
public class MatrizAutorizacionTests
{
    private const string Inexistente = "999999";
    private static readonly Rol[] Personal = [Rol.Secretaria, Rol.Odontologo, Rol.Administrador];
    private static readonly Rol[] Clinicos = [Rol.Odontologo, Rol.Administrador];
    private static readonly Rol[] SoloOdontologo = [Rol.Odontologo];
    private static readonly Rol[] SoloAdministrador = [Rol.Administrador];
    private static readonly Rol[] Cobros = [Rol.Secretaria, Rol.Administrador];
    private static readonly Rol[] SoloPaciente = [Rol.Paciente];
    private static readonly Rol[] Autenticados = [Rol.Secretaria, Rol.Odontologo, Rol.Administrador, Rol.Paciente];

    /// <summary>Marca los endpoints que reciben un archivo (multipart/form-data) en lugar de JSON.</summary>
    private static readonly object Multipart = new();

    /// <summary>{od} se reemplaza por el id de perfil del odontólogo de prueba.</summary>
    public static readonly IReadOnlyList<(string Metodo, string Ruta, Rol[] Permitidos, object? Cuerpo)> Matriz =
    [
        // Identidad
        ("GET", "/api/auth/me", Autenticados, null),
        ("GET", "/api/pacientes?pageIndex=1&pageSize=5", Personal, null),
        ("GET", $"/api/pacientes/{Inexistente}", Personal, null),
        ("GET", $"/api/pacientes/{Inexistente}/turnos", Personal, null),
        ("GET", "/api/paneles/recepcion", Cobros, null),
        ("GET", "/api/caja", Cobros, null),
        ("GET", "/api/personal", SoloAdministrador, null),
        ("GET", "/api/clinica", Autenticados, null),
        ("PUT", "/api/clinica", SoloAdministrador, new { }),
        ("POST", "/api/personal/odontologos", SoloAdministrador, new { }),
        ("POST", "/api/personal/secretarias", SoloAdministrador, new { }),
        ("POST", $"/api/personal/{Inexistente}/baja", SoloAdministrador, null),
        ("POST", $"/api/personal/{Inexistente}/reactivar", SoloAdministrador, null),
        ("POST", $"/api/personal/{Inexistente}/restablecer-contrasena", SoloAdministrador, new { passwordNueva = "clave2026" }),
        ("GET", "/api/cuentas/saldos", Cobros, null),
        ("GET", "/api/paneles/odontologo", SoloOdontologo, null),
        ("GET", "/api/paneles/indicadores", SoloAdministrador, null),
        ("POST", "/api/pacientes", Personal, new { }),
        ("PUT", $"/api/pacientes/{Inexistente}", Personal, new { }),
        ("DELETE", $"/api/pacientes/{Inexistente}", Personal, null),
        ("PATCH", $"/api/pacientes/{Inexistente}/reactivar", Personal, null),
        ("GET", "/api/odontologos", Personal, null),
        ("GET", $"/api/odontologos/{Inexistente}/horarios", Personal, null),
        ("POST", $"/api/odontologos/{Inexistente}/horarios", Personal, new { }),
        ("PUT", $"/api/odontologos/{{od}}/horarios/{Inexistente}", Personal, new { diaSemana = 1, horaInicio = "09:00", horaFin = "10:00", duracionTurnoMinutos = 30 }),
        ("DELETE", $"/api/odontologos/{{od}}/horarios/{Inexistente}", Personal, null),

        // Prestaciones
        ("GET", "/api/prestaciones", Personal, null),
        ("GET", $"/api/prestaciones/{Inexistente}", Personal, null),
        ("GET", "/api/prestaciones/todas", SoloAdministrador, null),
        ("POST", "/api/prestaciones", SoloAdministrador, new { }),
        ("PUT", $"/api/prestaciones/{Inexistente}", SoloAdministrador, new { }),
        ("DELETE", $"/api/prestaciones/{Inexistente}", SoloAdministrador, null),
        ("PATCH", $"/api/prestaciones/{Inexistente}/reactivar", SoloAdministrador, null),

        // Historia clínica y adjuntos
        ("GET", $"/api/pacientes/{Inexistente}/historia-clinica", Clinicos, null),
        ("GET", $"/api/pacientes/{Inexistente}/historia-clinica/evolucion", Clinicos, null),
        ("GET", $"/api/pacientes/{Inexistente}/historia-clinica/prestaciones", Clinicos, null),
        ("POST", $"/api/pacientes/{Inexistente}/historia-clinica/entradas", SoloOdontologo, new { comentario = "Matriz" }),
        ("PUT", $"/api/pacientes/{Inexistente}/historia-clinica/alertas", SoloOdontologo, new { alertasMedicas = "Matriz" }),
        ("GET", $"/api/historia-clinica/entradas/{Inexistente}/adjuntos", Clinicos, null),
        ("POST", $"/api/historia-clinica/entradas/{Inexistente}/adjuntos", SoloOdontologo, Multipart),
        ("GET", $"/api/historia-clinica/adjuntos/{Inexistente}/contenido", Clinicos, null),

        // Odontograma
        ("GET", "/api/odontograma/condiciones", Clinicos, null),
        ("GET", $"/api/odontograma/pacientes/{Inexistente}", Clinicos, null),
        ("GET", $"/api/odontograma/pacientes/{Inexistente}/piezas/16/historial", Clinicos, null),
        ("POST", $"/api/odontograma/pacientes/{Inexistente}/piezas/estados", SoloOdontologo, new { }),
        ("POST", $"/api/odontograma/pacientes/{Inexistente}/inicial/cerrar", SoloOdontologo, null),
        ("DELETE", $"/api/odontograma/pacientes/{Inexistente}/inicial/piezas/16/estados/1", SoloOdontologo, null),

        // Obras sociales y afiliaciones
        ("GET", "/api/obras-sociales", Personal, null),
        ("GET", "/api/obras-sociales/todas", SoloAdministrador, null),
        ("GET", $"/api/obras-sociales/{Inexistente}", Personal, null),
        ("POST", "/api/obras-sociales", SoloAdministrador, new { }),
        ("PUT", $"/api/obras-sociales/{Inexistente}", SoloAdministrador, new { }),
        ("DELETE", $"/api/obras-sociales/{Inexistente}", SoloAdministrador, null),
        ("PATCH", $"/api/obras-sociales/{Inexistente}/reactivar", SoloAdministrador, null),
        ("GET", $"/api/pacientes/{Inexistente}/afiliaciones", Personal, null),
        ("POST", $"/api/pacientes/{Inexistente}/afiliaciones", Personal, new { obraSocialId = 1, numeroAfiliado = "123456" }),
        ("PUT", $"/api/afiliaciones/{Inexistente}", Personal, new { numeroAfiliado = "123456" }),
        ("DELETE", $"/api/afiliaciones/{Inexistente}", Personal, null),
        ("POST", $"/api/afiliaciones/{Inexistente}/verificar", Personal, null),

        // Cuenta corriente y presupuestos
        ("GET", $"/api/pacientes/{Inexistente}/cuenta-corriente", Personal, null),
        ("GET", $"/api/pacientes/{Inexistente}/atenciones-pendientes", Personal, null),
        ("POST", "/api/cargos/atencion", Personal, new { entradaId = 999999 }),
        ("POST", $"/api/pacientes/{Inexistente}/cargos", Cobros, new { concepto = "Matriz", importe = 1 }),
        ("POST", $"/api/cargos/{Inexistente}/cuotas", Cobros, new { cantidad = 3, primerVencimiento = "2099-01-05" }),
        ("POST", $"/api/cargos/{Inexistente}/pagos", Cobros, new { monto = 1, medio = "Efectivo" }),
        ("POST", $"/api/cargos/{Inexistente}/anular", Cobros, new { motivo = "Matriz" }),
        ("GET", $"/api/pacientes/{Inexistente}/presupuestos", Personal, null),
        ("POST", $"/api/pacientes/{Inexistente}/presupuestos", SoloOdontologo, new { items = Array.Empty<object>() }),
        ("POST", $"/api/presupuestos/{Inexistente}/aceptar", Personal, new { }),
        ("POST", $"/api/presupuestos/{Inexistente}/rechazar", Personal, null),

        // Presentaciones a obras sociales
        ("GET", "/api/presentaciones", Cobros, null),
        ("GET", $"/api/presentaciones/{Inexistente}", Cobros, null),
        ("POST", "/api/presentaciones/armar", Cobros, new { obraSocialId = 999999, anio = 2026, mes = 1 }),
        ("POST", $"/api/presentaciones/{Inexistente}/items/1/cargado-en-portal", Cobros, new { codigoAutorizacion = "X" }),
        ("POST", $"/api/presentaciones/{Inexistente}/presentar", Cobros, null),
        ("POST", $"/api/presentaciones/{Inexistente}/items/1/resultado", Cobros, new { aceptado = true }),

        // Notificaciones
        ("POST", "/api/notificaciones/recordatorios", SoloAdministrador, null),

        // Portal del paciente
        ("GET", "/api/portal/odontologos", SoloPaciente, null),
        ("GET", $"/api/portal/odontologos/{Inexistente}/disponibilidad", SoloPaciente, null),
        ("GET", "/api/portal/turnos", SoloPaciente, null),
        ("POST", "/api/portal/turnos", SoloPaciente, new { odontologoId = 999999, fecha = "2099-01-05", horaInicio = "09:00" }),
        ("POST", $"/api/portal/turnos/{Inexistente}/cancelar", SoloPaciente, new { motivo = "Matriz" }),
        ("GET", "/api/portal/atenciones", SoloPaciente, null),
        ("GET", "/api/portal/odontograma", SoloPaciente, null),
        ("GET", "/api/portal/odontograma/piezas/16/historial", SoloPaciente, null),
        ("GET", "/api/portal/odontograma/cambios-por-atencion", SoloPaciente, null),
        ("GET", "/api/portal/mis-datos", SoloPaciente, null),
        ("PUT", "/api/portal/mis-datos/contacto", SoloPaciente, new { }),
        ("POST", "/api/portal/mis-datos/contrasena", SoloPaciente, new { }),
        ("GET", "/api/portal/cuenta", SoloPaciente, null),
        ("POST", $"/api/portal/cargos/{Inexistente}/pago-en-linea", SoloPaciente, null),
        ("GET", "/api/portal/cobertura", SoloPaciente, null),

        // Turnos: el endpoint exige sesión y el caso de uso decide por rol y pertenencia.
        ("GET", "/api/turnos/agenda?odontologoId={od}&fecha=2099-01-05", Personal, null),
        ("GET", "/api/turnos/historial?desde=2099-01-01&hasta=2099-01-31&odontologoId={od}", Personal, null),
        ("GET", $"/api/turnos/{Inexistente}/detalle-administrativo", Personal, null),
        ("POST", "/api/turnos/entre-turnos", Personal,
            new { odontologoId = "{od}", fecha = "2099-01-05", nombre = "Matriz", telefono = "1100000000" }),
        ("GET", $"/api/turnos/{Inexistente}", Autenticados, null),
        ("POST", $"/api/turnos/{Inexistente}/llegada", Personal, null),
        ("POST", $"/api/turnos/{Inexistente}/reprogramar", Personal, new { fecha = "2030-01-07", horaInicio = "09:00" }),
        ("POST", $"/api/turnos/{Inexistente}/iniciar", Autenticados, null),
        ("POST", $"/api/turnos/{Inexistente}/finalizar", Autenticados, null),
        ("POST", $"/api/turnos/{Inexistente}/ausente", Autenticados, null),
        ("POST", $"/api/turnos/{Inexistente}/cancelar", Autenticados, new { motivo = "Matriz" }),
        ("POST", $"/api/turnos/{Inexistente}/vincular-paciente", Autenticados, new { pacienteId = 1 }),
    ];

    public static TheoryData<string, string, string> Casos()
    {
        var datos = new TheoryData<string, string, string>();
        foreach (var (metodo, ruta, _, _) in Matriz)
        {
            datos.Add(metodo, ruta, "Anonimo");
            foreach (var rol in Enum.GetValues<Rol>())
                datos.Add(metodo, ruta, rol.ToString());
        }
        return datos;
    }

    private readonly ApiFixture _api;

    public MatrizAutorizacionTests(ApiFixture api) => _api = api;

    [Theory]
    [MemberData(nameof(Casos))]
    public async Task Endpoint_CuandoLoUsaCadaRol_EntoncesRespetaLaMatriz(string metodo, string ruta, string rol)
    {
        var fila = Matriz.Single(f => f.Metodo == metodo && f.Ruta == ruta);
        var odontologoId = await _api.OdontologoDePruebaIdAsync();
        var cliente = rol == "Anonimo"
            ? _api.ClienteAnonimo()
            : await _api.ClienteComoAsync(Enum.Parse<Rol>(rol));

        var pedido = new HttpRequestMessage(new HttpMethod(metodo), ruta.Replace("{od}", odontologoId.ToString()));
        if (ReferenceEquals(fila.Cuerpo, Multipart))
            pedido.Content = FormularioConArchivo();
        else if (fila.Cuerpo is not null)
            pedido.Content = JsonContent.Create(Reemplazar(fila.Cuerpo, odontologoId));

        var respuesta = await cliente.SendAsync(pedido);
        var estado = respuesta.StatusCode;

        if (rol == "Anonimo")
            Assert.Equal(HttpStatusCode.Unauthorized, estado);
        else if (fila.Permitidos.Contains(Enum.Parse<Rol>(rol)))
            Assert.True(estado is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden),
                $"{rol} debería poder usar {metodo} {ruta}, pero respondió {(int)estado}.");
        else
            Assert.Equal(HttpStatusCode.Forbidden, estado);
    }

    private static MultipartFormDataContent FormularioConArchivo()
    {
        var archivo = new ByteArrayContent("%PDF-1.4"u8.ToArray());
        archivo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        return new MultipartFormDataContent { { archivo, "archivo", "matriz.pdf" } };
    }

    /// <summary>Sustituye el marcador {od} en los cuerpos anónimos por el id real del odontólogo.</summary>
    private static object Reemplazar(object cuerpo, int odontologoId)
    {
        var propiedades = cuerpo.GetType().GetProperties()
            .ToDictionary(p => p.Name, p => p.GetValue(cuerpo) is "{od}" ? odontologoId : p.GetValue(cuerpo));
        return propiedades;
    }
}
