using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Turnos de un paciente para su ficha: primero los próximos (del más cercano) y después los
/// anteriores (del más reciente). Lo consulta el personal; no incluye datos clínicos.
/// </summary>
public class ListarTurnosDePacienteUseCase
{
    private readonly ITurnoRepository _turnos;
    private readonly IConsultaPerfiles _perfiles;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;

    public ListarTurnosDePacienteUseCase(
        ITurnoRepository turnos, IConsultaPerfiles perfiles, IUsuarioActual usuario, IReloj reloj)
    {
        _turnos = turnos;
        _perfiles = perfiles;
        _usuario = usuario;
        _reloj = reloj;
    }

    public async Task<IReadOnlyList<TurnoFichaDto>> EjecutarAsync(int pacienteId, CancellationToken ct = default)
    {
        if (!PermisosTurno.EsPersonal(_usuario) && !PermisosTurno.EsOdontologo(_usuario))
            throw new AccesoDenegadoException("Solo el personal de la clínica consulta los turnos de un paciente.");
        Guard.IdValido(pacienteId, "Paciente");
        if (!await _perfiles.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");

        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);
        var turnos = await _turnos.ListarPorPacienteAsync(pacienteId, ct);
        var odontologos = await _perfiles.ObtenerOdontologosAsync(turnos.Select(t => t.OdontologoId), ct);

        var dtos = turnos.Select(t => new TurnoFichaDto(
                t.Id, t.Tipo, t.Estado, t.Fecha,
                t.HoraInicio is { } hi ? TurnoMapeo.AHoraTexto(hi) : null,
                t.HoraFin is { } hf ? TurnoMapeo.AHoraTexto(hf) : null,
                t.OdontologoId,
                odontologos.GetValueOrDefault(t.OdontologoId)?.Nombre ?? $"Odontólogo #{t.OdontologoId}",
                t.Motivo,
                EsProximo: t.EstaActivo && t.Fecha >= hoy,
                t.MotivoCancelacion,
                t.TurnoOriginalId,
                t.ReprogramadoATurnoId))
            .ToList();

        return dtos.Where(t => t.EsProximo).OrderBy(t => t.Fecha).ThenBy(t => t.HoraInicio)
            .Concat(dtos.Where(t => !t.EsProximo))
            .ToList();
    }
}
