using Clinica.Dominio.HistoriaClinica;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.ObrasSociales;
using Clinica.Dominio.Odontograma;
using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Comun;
using Microsoft.EntityFrameworkCore;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;

namespace Clinica.Infraestructura.Persistencia;

/// <summary>
/// Datos de demostración SOLO para desarrollo: pacientes con cobertura, turnos atendidos con su
/// atención, odontogramas, cargos (particulares, con obra social y en cuotas), pagos, ausencias, una
/// cancelación, un presupuesto y la agenda de hoy y de mañana. Las fechas son relativas al día en que
/// se cargan, así el sistema siempre muestra actividad reciente.
/// Se crea todo con las entidades del dominio, que validan sus reglas. Es idempotente: solo se carga
/// sobre una base sin turnos y después de los usuarios de prueba y los catálogos.
/// </summary>
public static class DatosDemoSeeder
{
    private static readonly RelojClinica Reloj = new();

    public static async Task SeedAsync(ClinicaDbContext db, CancellationToken ct = default)
    {
        if (await db.Turnos.AnyAsync(ct))
            return;

        var odontologo = await db.Odontologos.OrderBy(o => o.Id).FirstOrDefaultAsync(ct);
        var secretaria = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == "secretaria@clinica.test", ct);
        var juan = await db.Pacientes.FirstOrDefaultAsync(p => p.Dni == "30111222", ct);
        var maria = await db.Pacientes.FirstOrDefaultAsync(p => p.Dni == "12345678", ct);
        if (odontologo is null || secretaria is null || juan is null || maria is null)
            return; // Sin los usuarios de prueba no hay a quién asignar los datos.

        var prestaciones = await db.Prestaciones.ToDictionaryAsync(p => p.Codigo, ct);
        var condiciones = await db.CondicionesDentales.ToDictionaryAsync(c => c.Codigo, ct);
        var obras = await db.ObrasSociales.ToDictionaryAsync(o => o.Codigo, ct);
        if (!prestaciones.ContainsKey("01.01") || !condiciones.ContainsKey("CAR") || !obras.ContainsKey("OSDE"))
            return; // Los catálogos se cargan antes; si faltan, no se arman datos incompletos.

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var hoy = DateOnly.FromDateTime(Reloj.AhoraEnClinica);
        var od = odontologo.Id;
        var usuarioSecretaria = secretaria.Id;

        // ---------- Pacientes y cobertura ----------
        var lucia = new PacientePerfil("Lucía", "Fernández", "35222333", "3815551001", new DateOnly(1994, 8, 21), hoy, "Av. Mitre 450");
        var martin = new PacientePerfil("Martín", "Ruiz", "40111444", "3815551002", new DateOnly(1999, 1, 9), hoy);
        var ana = new PacientePerfil("Ana", "Torres", "28999555", "3815551003", new DateOnly(1981, 11, 30), hoy, "Laprida 1200");
        var diego = new PacientePerfil("Diego", "Sosa", "45333666", "3815551004", new DateOnly(2004, 4, 2), hoy);
        db.Pacientes.AddRange(lucia, martin, ana, diego);
        await db.SaveChangesAsync(ct);

        var osde = obras["OSDE"];
        var afiliacionJuan = new Afiliacion(juan.Id, osde.Id, "61234567801", "310");
        afiliacionJuan.RegistrarVerificacion(EstadoVerificacion.Activa, DateTime.UtcNow, "Verificada en el portal");
        db.Afiliaciones.Add(afiliacionJuan);
        if (obras.TryGetValue("GALENO", out var galeno))
            db.Afiliaciones.Add(new Afiliacion(lucia.Id, galeno.Id, "GA-778899", "Plata"));

        // ---------- Turnos ----------
        Turno Programado(PacientePerfil paciente, DateOnly fecha, int hora, int minuto, string motivo)
        {
            var inicio = new TimeOnly(hora, minuto);
            var turno = Turno.CrearProgramado(od, paciente.Id, fecha, inicio, inicio.AddMinutes(30), motivo,
                OrigenCreacion.TelefonoSecretaria, usuarioSecretaria);
            db.Turnos.Add(turno);
            return turno;
        }

        var tJuan1 = Atendido(Programado(juan, DiaHabil(hoy, -20), 9, 0, "Primera consulta"));
        var tMaria = Atendido(Programado(maria, DiaHabil(hoy, -15), 9, 30, "Limpieza"));
        var tJuan2 = Atendido(Programado(juan, DiaHabil(hoy, -10), 10, 0, "Arreglo de caries"));
        var tLucia = Atendido(Programado(lucia, hoy.AddDays(-65), 11, 0, "Dolor en molar"));
        var tMartin = Atendido(Programado(martin, DiaHabil(hoy, -5), 12, 0, "Urgencia: dolor"));
        var tAna = Atendido(Programado(ana, DiaHabil(hoy, -3), 9, 0, "Control preventivo"));
        Programado(diego, DiaHabil(hoy, -8), 10, 30, "Control").MarcarAusente();
        Programado(ana, DiaHabil(hoy, -7), 11, 30, "Control").Cancelar("Viaje", usuarioSecretaria);

        // Hoy y mañana: agenda de la recepción, panel del odontólogo y recordatorios.
        Programado(juan, hoy, 11, 0, "Control de la restauración").RegistrarLlegada(new TimeOnly(10, 50));
        Programado(diego, hoy, 11, 30, "Control");
        Programado(lucia, hoy, 12, 0, "Evaluación de corona");
        Programado(maria, DiaHabil(hoy, 1), 9, 0, "Control");
        Programado(martin, DiaHabil(hoy, 1), 9, 30, "Control");
        await db.SaveChangesAsync(ct);

        // ---------- Historias clínicas y atenciones ----------
        var fechas = new Dictionary<EntradaHistoriaClinica, DateTime>();

        HistoriaClinicaPaciente Historia(PacientePerfil paciente, string? alertas = null)
        {
            var historia = new HistoriaClinicaPaciente(paciente.Id);
            historia.ActualizarAlertasMedicas(alertas);
            db.HistoriasClinicas.Add(historia);
            return historia;
        }

        PrestacionRealizada Prestacion(string codigo, int? pieza = null)
        {
            var p = prestaciones[codigo];
            return new PrestacionRealizada(p.Codigo, p.Titulo, p.PrecioParticular, 1, pieza);
        }

        EntradaHistoriaClinica Atencion(HistoriaClinicaPaciente historia, Turno turno, string comentario, params PrestacionRealizada[] realizadas)
        {
            var entrada = historia.AgregarEntrada(od, comentario, realizadas, turnoId: turno.Id);
            fechas[entrada] = turno.Fecha.ToDateTime(turno.HoraInicio!.Value.AddMinutes(25));
            return entrada;
        }

        var hcJuan = Historia(juan);
        var hcMaria = Historia(maria, "Hipertensa. Toma anticoagulantes: consultar antes de extracciones.");
        var hcLucia = Historia(lucia, "Alergia a la penicilina.");
        var hcMartin = Historia(martin);
        var hcAna = Historia(ana);

        var eJuan1 = Atencion(hcJuan, tJuan1, "Primera consulta. Caries oclusales en 16 y 26; falta la 36. Se indica restauración de la 16.",
            Prestacion("01.01"));
        var eMaria = Atencion(hcMaria, tMaria, "Tartrectomía completa. Caries incipiente en 46; se indica extracción de la 18.",
            Prestacion("05.01"));
        var eJuan2 = Atencion(hcJuan, tJuan2, "Restauración con resina de la 16, cara oclusal. Sin complicaciones.",
            Prestacion("02.08", 16));
        var eLucia = Atencion(hcLucia, tLucia, "Tratamiento de conducto en la 36. Se presupuesta corona.",
            Prestacion("03.02", 36));
        Atencion(hcMartin, tMartin, "Urgencia por dolor en la 21. Se medica y se cita a control.", Prestacion("01.04", 21));
        var eAna = Atencion(hcAna, tAna, "Control preventivo y topicación con flúor.", Prestacion("01.01"), Prestacion("07.01"));
        await db.SaveChangesAsync(ct);

        // ---------- Odontogramas ----------
        var fechasEstados = new Dictionary<EstadoPieza, DateTime>();
        void Estado(OdontogramaEntidad o, int fdi, string condicion, EtapaPieza etapa, SuperficieDental? cara,
            string? observaciones, EntradaHistoriaClinica entrada) =>
            fechasEstados[o.RegistrarEstadoPieza(fdi, condiciones[condicion], etapa, cara, observaciones, entrada.Id)] = fechas[entrada];

        var inicialJuan = OdontogramaEntidad.CrearInicial(juan.Id);
        Estado(inicialJuan, 16, "CAR", EtapaPieza.Existente, SuperficieDental.Oclusal, "Caries profunda", eJuan1);
        Estado(inicialJuan, 26, "CAR", EtapaPieza.Existente, SuperficieDental.Oclusal, "Caries incipiente; controlar", eJuan1);
        Estado(inicialJuan, 36, "AUS", EtapaPieza.Existente, null, "Extraída hace años", eJuan1);
        inicialJuan.Cerrar(odontologo.UsuarioId, Reloj.AUtc(fechas[eJuan1]));
        var evolutivoJuan = OdontogramaEntidad.CrearEvolutivo(juan.Id);
        Estado(evolutivoJuan, 16, "OBT", EtapaPieza.Realizado, SuperficieDental.Oclusal, "Resina compuesta", eJuan2);

        var inicialMaria = OdontogramaEntidad.CrearInicial(maria.Id);
        Estado(inicialMaria, 46, "CAR", EtapaPieza.Existente, SuperficieDental.Oclusal, "Caries incipiente", eMaria);
        Estado(inicialMaria, 18, "EXT", EtapaPieza.Planificado, null, "Consultar con el cardiólogo antes", eMaria);

        var inicialLucia = OdontogramaEntidad.CrearInicial(lucia.Id);
        Estado(inicialLucia, 36, "END", EtapaPieza.Realizado, null, "Conducto en tres raíces", eLucia);
        Estado(inicialLucia, 36, "COR", EtapaPieza.Planificado, null, "Corona presupuestada", eLucia);
        db.Odontogramas.AddRange(inicialJuan, evolutivoJuan, inicialMaria, inicialLucia);

        // ---------- Cargos y pagos ----------
        DateTime PagoUtc(DateOnly fecha, int hora) => Reloj.AUtc(fecha.ToDateTime(new TimeOnly(hora, 15)));

        Cargo CargoDe(EntradaHistoriaClinica entrada, Turno turno, PacientePerfil paciente, CoberturaCargo? cobertura = null)
        {
            var items = entrada.Prestaciones.Select(p => new ItemCargo(p.Codigo, p.Titulo, p.PrecioUnitario, p.Cantidad, p.PiezaDental));
            var cargo = new Cargo(paciente.Id, turno.Fecha, $"Atención del {turno.Fecha:dd/MM/yyyy}", OrigenCargo.Atencion,
                items, cobertura, turno.Id, entrada.Id);
            db.Cargos.Add(cargo);
            return cargo;
        }

        var coberturaJuan = new CoberturaCargo(osde.Id, afiliacionJuan.NumeroAfiliado, osde.PorcentajeCobertura);
        var cJuan1 = CargoDe(eJuan1, tJuan1, juan, coberturaJuan);
        cJuan1.RegistrarPago(cJuan1.MontoPaciente, MedioPago.Efectivo, PagoUtc(tJuan1.Fecha, 9), usuarioSecretaria);
        var cJuan2 = CargoDe(eJuan2, tJuan2, juan, coberturaJuan);
        cJuan2.RegistrarPago(cJuan2.MontoPaciente, MedioPago.Debito, PagoUtc(tJuan2.Fecha, 10), usuarioSecretaria);

        var cMaria = CargoDe(eMaria, tMaria, maria);
        cMaria.RegistrarPago(10000m, MedioPago.Efectivo, PagoUtc(tMaria.Fecha, 9), usuarioSecretaria); // queda saldo

        var cLucia = CargoDe(eLucia, tLucia, lucia);
        cLucia.FinanciarEnCuotas(3, tLucia.Fecha.AddDays(5)); // una cuota pagada y otra vencida
        cLucia.RegistrarPago(Math.Round(cLucia.MontoPaciente / 3, 2), MedioPago.Transferencia, PagoUtc(tLucia.Fecha.AddDays(4), 11), usuarioSecretaria);

        var cAna = CargoDe(eAna, tAna, ana);
        cAna.RegistrarPago(cAna.MontoPaciente, MedioPago.Credito, PagoUtc(hoy, 9), usuarioSecretaria); // aparece en la caja de hoy
        // La atención de Martín queda sin facturar: aparece en la bandeja de pendientes.

        db.Presupuestos.Add(new Presupuesto(lucia.Id, od, DiaHabil(hoy, -2),
            [new ItemPresupuesto(prestaciones["04.05"].Codigo, prestaciones["04.05"].Titulo, prestaciones["04.05"].PrecioParticular, 1, 36)],
            "Corona sobre la 36 tratada con conducto."));
        await db.SaveChangesAsync(ct);

        // Las fechas de creación las pone el contexto al guardar: se llevan al día de cada atención
        // para que la historia clínica y el odontograma "a una fecha" se vean como en la realidad.
        foreach (var (entrada, fecha) in fechas)
        {
            var utc = Reloj.AUtc(fecha);
            await db.EntradasHistoriaClinica.Where(e => e.Id == entrada.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.FechaCreacion, utc), ct);
        }
        foreach (var (estado, fecha) in fechasEstados)
        {
            var utc = Reloj.AUtc(fecha);
            await db.EstadosPieza.Where(e => e.Id == estado.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.FechaCreacion, utc), ct);
        }

        await transaccion.CommitAsync(ct);
    }

    /// <summary>Turno ya atendido: pasa por en curso y queda finalizado.</summary>
    private static Turno Atendido(Turno turno)
    {
        turno.Iniciar();
        turno.Finalizar();
        return turno;
    }

    /// <summary>Día hábil (lunes a viernes) a cierta cantidad de días hábiles de la fecha.</summary>
    public static DateOnly DiaHabil(DateOnly desde, int diasHabiles)
    {
        var paso = Math.Sign(diasHabiles);
        var fecha = desde;
        for (var restantes = Math.Abs(diasHabiles); restantes > 0;)
        {
            fecha = fecha.AddDays(paso);
            if (fecha.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                restantes--;
        }
        return fecha;
    }
}
