using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Paneles.Dtos;
using Clinica.Aplicacion.Paneles.Puertos;
using Clinica.Aplicacion.Turnos;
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
