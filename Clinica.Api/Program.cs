using Clinica.Api.Documentacion;
using Clinica.Api.Middleware;
using Clinica.Api.Seguridad;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.HistoriaClinica.Puertos;
using Clinica.Aplicacion.HistoriaClinica.Servicios;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Notificaciones.Puertos;
using Clinica.Aplicacion.Notificaciones.Servicios;
using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Clinica.Aplicacion.Odontograma.Puertos;
using Clinica.Aplicacion.Odontograma.Servicios;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Aplicacion.Pagos.Servicios;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Aplicacion.Turnos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.HistoriaClinica;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.ObrasSociales;
using Clinica.Dominio.Odontograma;
using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Comun;
using Clinica.Infraestructura.HistoriaClinica.Almacenamiento;
using Clinica.Infraestructura.HistoriaClinica.Consultas;
using Clinica.Infraestructura.HistoriaClinica.Repositorios;
using Clinica.Infraestructura.Identidad.Consultas;
using Clinica.Aplicacion.Configuracion;
using Clinica.Dominio.Configuracion;
using Clinica.Infraestructura.Configuracion;
using Clinica.Infraestructura.Identidad.Repositorios;
using Clinica.Infraestructura.Identidad.Seguridad;
using Clinica.Infraestructura.Notificaciones;
using Clinica.Infraestructura.ObrasSociales.Consultas;
using Clinica.Infraestructura.ObrasSociales.Repositorios;
using Clinica.Infraestructura.ObrasSociales.Servicios;
using Clinica.Infraestructura.Odontograma.Consultas;
using Clinica.Infraestructura.Odontograma.Repositorios;
using Clinica.Infraestructura.Pagos.Consultas;
using Clinica.Infraestructura.Pagos.Repositorios;
using Clinica.Infraestructura.Pagos.Servicios;
using Clinica.Infraestructura.Persistencia;
using Clinica.Infraestructura.Turnos.Consultas;
using Clinica.Infraestructura.Turnos.Datos;
using Clinica.Aplicacion.Paneles.Puertos;
using Clinica.Aplicacion.Paneles.Servicios;
using Clinica.Infraestructura.Paneles;
using Clinica.Infraestructura.Turnos.Repositorios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// 1. Base de datos con MySQL Pomelo
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ClinicaDbContext>(options =>
{
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

// 2. Controladores y OpenAPI
// Los enums viajan como texto ("Operatoria") en lugar de números
// Un cuerpo ilegible (JSON mal formado, un enum inexistente) responde 400 con mensajes en español.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = RespuestaValidacion.Crear);
builder.Services.AddOpenApi(opciones => opciones.AddDocumentTransformer<BearerSecurityTransformer>());

// 3. Errores -> respuestas HTTP
builder.Services.AddProblemDetails();
builder.Services.AddLimiteIntentos(builder.Configuration);
builder.Services.AddExceptionHandler<ManejadorExcepciones>();

// 4. CORS (orígenes leídos desde la configuración)
builder.Services.AddCors(opciones => opciones.AddPolicy("Frontend", politica => politica
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
    .AllowAnyHeader()
    .AllowAnyMethod()));

// 5. Configuración JWT con validación al inicio
builder.Services.AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.Seccion))
    .Validate(s => s.SecretKey.Length >= 32, "Jwt:SecretKey debe tener al menos 32 caracteres.")
    .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer) && !string.IsNullOrWhiteSpace(s.Audience),
        "Jwt:Issuer y Jwt:Audience son obligatorios.")
    .Validate(s => s.ExpirationMinutes > 0, "Jwt:ExpirationMinutes debe ser mayor a 0.")
    .ValidateOnStart();

// 6. Autenticación JWT Bearer
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtSettings>>((opciones, jwt) =>
    {
        var s = jwt.Value;

        // No renombrar claims: "sub" sigue siendo "sub" y "role" sigue siendo "role"
        opciones.MapInboundClaims = false;

        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = s.Issuer,
            ValidateAudience = true,
            ValidAudience = s.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(s.SecretKey)),
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = ClaimNombres.Rol,        // para [Authorize(Roles = "...")]
            NameClaimType = ClaimNombres.UsuarioId
        };
    });

builder.Services.AddAuthorization(PoliticasDeAutorizacion.Configurar);

// 7. Inyección de dependencias de Identidad
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPerfilRepository, PerfilRepository>();
builder.Services.AddScoped<IPersonalRepository, PersonalRepository>();
builder.Services.AddScoped<IConsultaPersonal, ConsultaPersonal>();
builder.Services.AddScoped<PersonalService>();
builder.Services.AddScoped<IDatosClinicaRepository, DatosClinicaRepository>();
builder.Services.AddScoped<DatosClinicaService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IJwtProvider, JwtProvider>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<RegistrarCuentaPacienteUseCase>();
builder.Services.AddScoped<IEjecutorTransacciones, EjecutorTransacciones>();
builder.Services.AddScoped<IPacienteRepository, PacienteRepository>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ClinicaDbContext>());
builder.Services.AddScoped<IPacienteService, PacienteService>();
builder.Services.AddScoped<ListarOdontologosActivosUseCase>();
builder.Services.AddScoped<RegistrarPacienteUseCase>();
builder.Services.AddScoped<IConsultaTurnosPaciente, ConsultaTurnosPaciente>();
builder.Services.AddScoped<IOdontologoConsulta, OdontologoConsulta>();

// 7b. Inyección de dependencias de Historia clínica
builder.Services.AddScoped<IPrestacionRepository, PrestacionRepository>();
builder.Services.AddScoped<IPrestacionService, PrestacionService>();
builder.Services.AddScoped<IHistoriaClinicaRepository, HistoriaClinicaRepository>();
builder.Services.AddScoped<IArchivoAdjuntoRepository, ArchivoAdjuntoRepository>();
builder.Services.AddScoped<IConsultaPacientes, ConsultaPacientes>();
builder.Services.AddScoped<IConsultaTurnos, ConsultaTurnos>();
builder.Services.AddScoped<ObtenerHistoriaClinicaUseCase>();
builder.Services.AddScoped<RegistrarEntradaUseCase>();
builder.Services.AddScoped<ListarEvolucionUseCase>();
builder.Services.AddScoped<ListarAtencionesPacienteUseCase>();
builder.Services.AddScoped<IConsultaProfesionales, ConsultaProfesionales>();
builder.Services.AddScoped<ListarHistorialPrestacionesUseCase>();
builder.Services.AddScoped<ActualizarAlertasMedicasUseCase>();
builder.Services.AddScoped<AdjuntarArchivoUseCase>();
builder.Services.AddScoped<ListarAdjuntosUseCase>();
builder.Services.AddScoped<DescargarAdjuntoUseCase>();

// 7c. Inyección de dependencias de Turnos
builder.Services.AddScoped<ITurnoRepository, TurnoRepository>();
builder.Services.AddScoped<IHorarioDisponibleRepository, HorarioDisponibleRepository>();
builder.Services.AddScoped<IDisponibilidadService, DisponibilidadService>();
builder.Services.AddScoped<IConsultaPerfiles, ConsultaPerfiles>();
builder.Services.AddScoped<ProgramarTurnoUseCase>();
builder.Services.AddScoped<TurnosPacienteService>();
builder.Services.AddScoped<ProgramarTurnoUseCase>();
builder.Services.AddScoped<TurnosPacienteService>();
builder.Services.AddScoped<HistorialTurnosService>();
builder.Services.AddScoped<ListarTurnosDePacienteUseCase>();
builder.Services.AddScoped<ReprogramarTurnoUseCase>();
builder.Services.AddScoped<PanelesService>();
builder.Services.AddScoped<IConsultaPaneles, ConsultaPaneles>();
builder.Services.AddScoped<IConsultaHistorialTurnos, ConsultaHistorialTurnos>();
builder.Services.AddScoped<HorariosService>();
builder.Services.AddScoped<CrearEntreTurnoUseCase>();
builder.Services.AddScoped<IAccionesTurnoService, AccionesTurnoService>();
builder.Services.AddSingleton<IReloj, RelojClinica>();
builder.Services.AddScoped<ConsultarAgendaUseCase>();
builder.Services.AddScoped<ObtenerTurnoUseCase>();

// 7d. Inyección de dependencias de Odontograma
builder.Services.AddScoped<IOdontogramaRepository, OdontogramaRepository>();
builder.Services.AddScoped<IConsultaPacientesOdontograma, ConsultaPacientesOdontograma>();
builder.Services.AddScoped<ObtenerOdontogramaUseCase>();
builder.Services.AddScoped<OdontogramaPacienteService>();
builder.Services.AddScoped<MisDatosService>();
builder.Services.AddScoped<RegistrarEstadoPiezaUseCase>();
builder.Services.AddScoped<CerrarOdontogramaInicialUseCase>();
builder.Services.AddScoped<QuitarEstadoPiezaUseCase>();
builder.Services.AddScoped<ListarCondicionesDentalesUseCase>();

// 7e. Inyección de dependencias de Obras sociales
builder.Services.AddScoped<IObraSocialRepository, ObraSocialRepository>();
builder.Services.AddScoped<IAfiliacionRepository, AfiliacionRepository>();
builder.Services.AddScoped<IConsultaPacientesObrasSociales, ConsultaPacientesObrasSociales>();
builder.Services.AddScoped<IVerificadorAfiliacion, VerificadorAfiliacionSimulado>();
builder.Services.AddScoped<ObraSocialService>();
builder.Services.AddScoped<AfiliacionService>();
builder.Services.AddScoped<CoberturaPacienteUseCase>();
builder.Services.AddScoped<IPresentacionRepository, PresentacionRepository>();
builder.Services.AddScoped<IConsultaCargosCubiertos, ConsultaCargosCubiertos>();
builder.Services.AddScoped<PresentacionService>();

// 7f. Inyección de dependencias de Pagos (presupuestos y cuenta corriente)
builder.Services.AddScoped<ICargoRepository, CargoRepository>();
builder.Services.AddScoped<IPresupuestoRepository, PresupuestoRepository>();
builder.Services.AddScoped<IConsultaAtenciones, ConsultaAtenciones>();
builder.Services.AddScoped<IConsultaCoberturas, ConsultaCoberturas>();
builder.Services.AddScoped<IConsultaCatalogoPrestaciones, ConsultaCatalogoPrestaciones>();
builder.Services.AddScoped<IConsultaPacientesPagos, ConsultaPacientesPagos>();
builder.Services.AddScoped<IConsultaPresentaciones, ConsultaPresentaciones>();
builder.Services.AddScoped<IConsultaCaja, ConsultaCaja>();
builder.Services.AddScoped<CajaService>();
builder.Services.AddScoped<CuentaCorrienteService>();
builder.Services.AddScoped<CuentaPacienteService>();
builder.Services.AddScoped<IPasarelaPago, PasarelaPagoDeshabilitada>();

// Notificaciones: recordatorios de turno (hoy quedan en el registro de la aplicación)
builder.Services.AddScoped<IConsultaTurnosARecordar, ConsultaTurnosARecordar>();
builder.Services.AddScoped<INotificador, NotificadorRegistro>();
builder.Services.AddScoped<EnviarRecordatoriosUseCase>();
builder.Services.AddScoped<PresupuestoService>();
builder.Services.AddScoped<ObtenerHistorialPiezaUseCase>();

// 8. Usuario actual / Contexto HTTP
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
// 8b. Almacenamiento de archivos adjuntos (en disco, solo desarrollo)
builder.Services.AddOptions<AlmacenamientoSettings>()
    .Bind(builder.Configuration.GetSection(AlmacenamientoSettings.Seccion))
    .PostConfigure(s =>
    {
        // Una ruta relativa se resuelve contra la carpeta de la API.
        if (!string.IsNullOrWhiteSpace(s.RutaBase))
            s.RutaBase = Path.GetFullPath(s.RutaBase, builder.Environment.ContentRootPath);
    })
    .Validate(s => !string.IsNullOrWhiteSpace(s.RutaBase), "Almacenamiento:RutaBase es obligatoria.")
    .ValidateOnStart();
builder.Services.AddScoped<IAlmacenamientoArchivos, AlmacenamientoLocalArchivos>();
var app = builder.Build();

// 9. Base de datos.
// - Todos los entornos: migraciones (BaseDeDatos:MigrarAlIniciar, activo por defecto) y catálogos
//   (nomenclador, condiciones dentales y obras sociales), que son necesarios para operar.
// - Desarrollo y pruebas de integración: usuarios de prueba. Solo desarrollo: horarios y datos de
//   demostración. "Integracion" no carga user-secrets: las pruebas nunca toman la base local.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
    await InicializadorBaseDatos.PrepararAsync(db, app.Configuration.GetValue("BaseDeDatos:MigrarAlIniciar", true));

    // Instalación nueva (cualquier entorno): primer administrador desde la configuración, si se indicó.
    var adminInicial = app.Configuration.GetSection("AdministradorInicial").Get<AdministradorInicialSeeder.Datos>();
    if (adminInicial is not null
        && await AdministradorInicialSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), adminInicial))
        app.Logger.LogInformation("Se creó el administrador inicial {Email}.", adminInicial.Email);

    if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment(EntornosClinica.Integracion))
    {
        var passwordSeed = app.Configuration["Seed:Password"];
        if (string.IsNullOrWhiteSpace(passwordSeed))
            app.Logger.LogWarning("Seed:Password no está configurada: no se cargan usuarios de prueba.");
        else
            await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), passwordSeed);
    }

    // Solo en desarrollo: horarios típicos y datos de demostración (Seed:DatosDemo, activo por defecto).
    // Las pruebas de integración cargan sus propios datos.
    if (app.Environment.IsDevelopment())
    {
        await HorariosSeeder.SeedAsync(db);
        if (app.Configuration.GetValue("Seed:DatosDemo", true))
            await DatosDemoSeeder.SeedAsync(db);
    }
}

// 10. Pipeline HTTP y Middlewares
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// CORS antes de Authentication y Authorization
app.UseCors("Frontend");

// Límite de intentos en login y registro (por IP)
app.UseRateLimiter();

// El orden importa: primero "quién sos", después "qué podés hacer"
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Expone Program a las pruebas de integración (WebApplicationFactory<Program>).
public partial class Program;

/// <summary>Nombres de entorno propios de la API, además de los estándar de ASP.NET Core.</summary>
public static class EntornosClinica
{
    public const string Integracion = nameof(Integracion);
}
