using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Turnos desde el portal: los del propio paciente, la disponibilidad para reservar en línea,
/// la reserva y la cancelación. Siempre actúa sobre el paciente de la sesión.
/// </summary>
public class TurnosPacienteService
{
    public const int MaximoDiasConsulta = 14;

    private readonly ITurnoRepository _turnos;
    private readonly IHorarioDisponibleRepository _horarios;
    private readonly IConsultaPerfiles _perfiles;
    private readonly ProgramarTurnoUseCase _programar;
    private readonly IAccionesTurnoService _acciones;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;

    public TurnosPacienteService(
        ITurnoRepository turnos,
        IHorarioDisponibleRepository horarios,
        IConsultaPerfiles perfiles,
        ProgramarTurnoUseCase programar,
        IAccionesTurnoService acciones,
        IUsuarioActual usuario,
        IReloj reloj)
    {
        _turnos = turnos;
        _horarios = horarios;
        _perfiles = perfiles;
        _programar = programar;
        _acciones = acciones;
        _usuario = usuario;
        _reloj = reloj;
    }

    /// <summary>Turnos del paciente: primero los próximos (del más cercano al más lejano), después los anteriores.</summary>
    public async Task<IReadOnlyList<TurnoPacienteDto>> ListarMisTurnosAsync(CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        var ahora = _reloj.AhoraEnClinica;
        var hoy = DateOnly.FromDateTime(ahora);

        var turnos = await _turnos.ListarPorPacienteAsync(pacienteId, ct);
        var odontologos = await _perfiles.ObtenerOdontologosAsync(turnos.Select(t => t.OdontologoId), ct);

        TurnoPacienteDto Mapear(Turno t)
        {
            var od = odontologos.GetValueOrDefault(t.OdontologoId);
            var esProximo = t.EstaActivo && t.Fecha >= hoy;
            return new TurnoPacienteDto(
                t.Id, t.Tipo, t.Estado, t.Fecha,
                t.HoraInicio is { } hi ? TurnoMapeo.AHoraTexto(hi) : null,
                t.HoraFin is { } hf ? TurnoMapeo.AHoraTexto(hf) : null,
                t.OdontologoId,
                od?.Nombre ?? $"Odontólogo #{t.OdontologoId}",
                od?.Especialidad ?? string.Empty,
                t.Motivo,
                esProximo,
                PuedeCancelar: t.Estado == EstadoTurno.Pendiente && ReglasReservaPaciente.AdmiteCancelacion(t.Inicio, ahora));
        }

        var dtos = turnos.Select(Mapear).ToList();
        return dtos.Where(t => t.EsProximo).OrderBy(t => t.Fecha).ThenBy(t => t.HoraInicio)
            .Concat(dtos.Where(t => !t.EsProximo))
            .ToList();
    }

    /// <summary>
    /// Días con franjas libres del odontólogo a partir de una fecha. Solo incluye las franjas que se
    /// pueden reservar en línea (con la anticipación mínima).
    /// </summary>
    public async Task<IReadOnlyList<DiaDisponibleDto>> ConsultarDisponibilidadAsync(
        int odontologoId, DateOnly? desde, int dias, CancellationToken ct = default)
    {
        PermisosPaciente.ExigirPacienteActual(_usuario);
        Guard.IdValido(odontologoId, "Odontólogo");
        if (dias is < 1 or > MaximoDiasConsulta)
            throw new DomainException($"Se pueden consultar entre 1 y {MaximoDiasConsulta} días.");

        if (!await _perfiles.ExisteOdontologoActivoAsync(odontologoId, ct))
            throw new NoEncontradoException("el odontólogo");

        var ahora = _reloj.AhoraEnClinica;
        var hoy = DateOnly.FromDateTime(ahora);
        var inicio = desde is { } d && d > hoy ? d : hoy;

        var horarios = await _horarios.ListarPorOdontologoAsync(odontologoId, ct);
        if (horarios.Count == 0)
            return [];

        var resultado = new List<DiaDisponibleDto>();
        for (var fecha = inicio; fecha < inicio.AddDays(dias); fecha = fecha.AddDays(1))
        {
            var ocupados = await _turnos.ListarProgramadosActivosAsync(odontologoId, fecha, ct);
            var franjas = CalculadoraDisponibilidad
                .FranjasLibres(odontologoId, fecha, horarios, ocupados)
                .Where(f => ReglasReservaPaciente.AdmiteReserva(fecha.ToDateTime(f.Inicio), ahora))
                .Select(f => new FranjaLibreDto(TurnoMapeo.AHoraTexto(f.Inicio), TurnoMapeo.AHoraTexto(f.Fin)))
                .ToList();

            if (franjas.Count > 0)
                resultado.Add(new DiaDisponibleDto(fecha, franjas));
        }

        return resultado;
    }

    public Task<TurnoDto> ReservarAsync(ReservarTurnoDto dto, CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        // ProgramarTurnoUseCase deduce el origen Web del rol y aplica las reglas de reserva en línea.
        return _programar.EjecutarAsync(
            new ProgramarTurnoDto(dto.OdontologoId, pacienteId, dto.Fecha, dto.HoraInicio, dto.Motivo), ct);
    }

    public Task<TurnoDto> CancelarAsync(int turnoId, string? motivo, CancellationToken ct = default)
    {
        PermisosPaciente.ExigirPacienteActual(_usuario);
        var texto = string.IsNullOrWhiteSpace(motivo) ? "Cancelado por el paciente desde el portal" : motivo;
        return _acciones.CancelarAsync(turnoId, texto, ct);
    }
}
