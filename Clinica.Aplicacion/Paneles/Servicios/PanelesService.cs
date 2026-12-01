using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Paneles.Dtos;
using Clinica.Aplicacion.Paneles.Puertos;
using Clinica.Aplicacion.Turnos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Paneles.Servicios;

/// <summary>
/// Paneles de inicio por rol. La recepción ve la operación del día sin datos clínicos; el odontólogo
/// ve su agenda, sus pacientes recientes y las alertas médicas de los pacientes del día.
/// </summary>
public class PanelesService
{
    public const int DiasPendientesFacturar = 30;
    public const int MaximoProximasLlegadas = 10;
    public const int MaximoPacientesRecientes = 8;

    private readonly IConsultaPaneles _consulta;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;

    public PanelesService(IConsultaPaneles consulta, IUsuarioActual usuario, IReloj reloj)
    {
        _consulta = consulta;
        _usuario = usuario;
        _reloj = reloj;
    }

    public async Task<PanelRecepcionDto> ObtenerRecepcionAsync(CancellationToken ct = default)
    {
        if (!PermisosTurno.EsPersonal(_usuario))
            throw new AccesoDenegadoException("El panel de recepción es para la secretaría y el administrador.");

        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);
        var turnos = await _consulta.TurnosDelDiaAsync(hoy, null, ct);
        var pendientes = await _consulta.ContarPendientesFacturarAsync(hoy.AddDays(-DiasPendientesFacturar), hoy, ct);
        var inicioUtc = _reloj.AUtc(hoy.ToDateTime(TimeOnly.MinValue));
        var cobros = await _consulta.CobrosAsync(inicioUtc, _reloj.AUtc(hoy.AddDays(1).ToDateTime(TimeOnly.MinValue)), ct);

        return new PanelRecepcionDto(
            hoy, ResumirPorProfesional(turnos), ProximasLlegadas(turnos), pendientes, DiasPendientesFacturar, cobros,
            EnEspera: turnos.Count(EstaEnEspera));
    }

    public async Task<PanelOdontologoDto> ObtenerOdontologoAsync(CancellationToken ct = default)
    {
        if (!PermisosTurno.EsOdontologo(_usuario) || _usuario.OdontologoId is not > 0)
            throw new AccesoDenegadoException("El panel del odontólogo es solo para el profesional de la sesión.");
        var odontologoId = _usuario.OdontologoId.Value;

        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);
        var agenda = await _consulta.TurnosDelDiaAsync(hoy, odontologoId, ct);
        var recientes = await _consulta.PacientesRecientesAsync(odontologoId, hoy, MaximoPacientesRecientes, ct);

        // Alertas de los pacientes que todavía tienen turno hoy (los cancelados no vienen).
        var delDia = agenda
            .Where(t => t.PacienteId.HasValue && t.Estado != EstadoTurno.Cancelado)
            .GroupBy(t => t.PacienteId!.Value)
            .Select(g => g.First())
            .ToList();
        var alertas = await _consulta.AlertasMedicasAsync(delDia.Select(t => t.PacienteId!.Value), ct);

        return new PanelOdontologoDto(
            hoy,
            agenda,
            recientes,
            delDia
                .Where(t => alertas.ContainsKey(t.PacienteId!.Value))
                .Select(t => new AlertaPacienteDto(t.PacienteId!.Value, t.Paciente, t.HoraInicio, alertas[t.PacienteId!.Value]))
                .ToList());
    }

    /// <summary>Indicadores de un mes (por defecto, el actual). Solo el administrador.</summary>
    public async Task<IndicadoresMesDto> ObtenerIndicadoresAsync(int? anio, int? mes, CancellationToken ct = default)
    {
        if (!_usuario.TieneRol(nameof(RolUsuario.Administrador)))
            throw new AccesoDenegadoException("Los indicadores son para el administrador.");

        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);
        var periodoAnio = anio ?? hoy.Year;
        var periodoMes = mes ?? hoy.Month;
        if (periodoMes is < 1 or > 12 || periodoAnio < 2000)
            throw new DomainException("El período indicado no es válido.");
        var desde = new DateOnly(periodoAnio, periodoMes, 1);
        if (desde > hoy)
            throw new DomainException("No hay indicadores de un mes futuro.");
        var hasta = desde.AddMonths(1).AddDays(-1);

        var porProfesional = await _consulta.TurnosPorProfesionalAsync(desde, hasta, ct);
        var facturado = await _consulta.FacturadoAsync(desde, hasta, ct);
        var cobros = await _consulta.CobrosAsync(
            _reloj.AUtc(desde.ToDateTime(TimeOnly.MinValue)),
            _reloj.AUtc(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue)),
            ct);

        var atendidos = porProfesional.Sum(p => p.Atendidos);
        var ausentes = porProfesional.Sum(p => p.Ausentes);
        return new IndicadoresMesDto(
            periodoAnio,
            periodoMes,
            atendidos,
            ausentes,
            porProfesional.Sum(p => p.Cancelados),
            Ausentismo(atendidos, ausentes),
            facturado,
            cobros.Total,
            cobros.PorMedio,
            porProfesional
                .Select(p => p with { PorcentajeAusentismo = Ausentismo(p.Atendidos, p.Ausentes) })
                .OrderByDescending(p => p.Atendidos)
                .ThenBy(p => p.Odontologo, StringComparer.CurrentCulture)
                .ToList());
    }

    /// <summary>Porcentaje de ausentes sobre los turnos que debían atenderse (con un decimal).</summary>
    public static decimal Ausentismo(int atendidos, int ausentes) =>
        atendidos + ausentes == 0 ? 0m : Math.Round(100m * ausentes / (atendidos + ausentes), 1);

    /// <summary>Totales del día por profesional, ordenados por nombre.</summary>
    public static IReadOnlyList<ResumenProfesionalDto> ResumirPorProfesional(IEnumerable<TurnoPanelDto> turnos) =>
        turnos
            .GroupBy(t => (t.OdontologoId, t.Odontologo))
            .Select(g => new ResumenProfesionalDto(
                g.Key.OdontologoId,
                g.Key.Odontologo,
                g.Count(),
                g.Count(t => t.Estado == EstadoTurno.Pendiente),
                g.Count(t => t.Estado == EstadoTurno.EnCurso),
                g.Count(t => t.Estado == EstadoTurno.Finalizado),
                g.Count(t => t.Estado == EstadoTurno.Ausente),
                g.Count(t => t.Estado == EstadoTurno.Cancelado)))
            .OrderBy(r => r.Odontologo, StringComparer.CurrentCulture)
            .ToList();

    /// <summary>Pendiente con la llegada registrada: el paciente está en la sala de espera.</summary>
    public static bool EstaEnEspera(TurnoPanelDto turno) =>
        turno.Estado == EstadoTurno.Pendiente && turno.HoraLlegada is not null;

    /// <summary>
    /// Pacientes en la clínica o que se esperan: primero los que están en atención, después los que
    /// ya llegaron y por último los pendientes, cada grupo por horario.
    /// </summary>
    public static IReadOnlyList<TurnoPanelDto> ProximasLlegadas(IEnumerable<TurnoPanelDto> turnos) =>
        turnos
            .Where(t => t.Estado is EstadoTurno.Pendiente or EstadoTurno.EnCurso)
            .OrderBy(t => t.Estado == EstadoTurno.EnCurso ? 0 : EstaEnEspera(t) ? 1 : 2)
            .ThenBy(t => t.HoraInicio ?? "99:99")
            .Take(MaximoProximasLlegadas)
            .ToList();
}
