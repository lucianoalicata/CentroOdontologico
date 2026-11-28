using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Agenda de un odontólogo en una fecha.
/// - Personal (secretaría o administrador): la de cualquier odontólogo.
/// - Odontólogo: solo la suya.
/// - Paciente: no accede a agendas.
/// Los turnos cancelados se ocultan salvo que se pidan explícitamente.
/// </summary>
public class ConsultarAgendaUseCase
{
    private readonly ITurnoRepository _turnos;
    private readonly IConsultaPerfiles _perfiles;
    private readonly IUsuarioActual _usuario;

    public ConsultarAgendaUseCase(ITurnoRepository turnos, IConsultaPerfiles perfiles, IUsuarioActual usuario)
    {
        _turnos = turnos;
        _perfiles = perfiles;
        _usuario = usuario;
    }

    public async Task<AgendaDiaDto> EjecutarAsync(
        int odontologoId, DateOnly fecha, bool incluirCancelados = false, CancellationToken ct = default)
    {
        Guard.IdValido(odontologoId, "Odontólogo");
        VerificarPermiso(odontologoId);

        var turnos = (await _turnos.ListarPorOdontologoYFechaAsync(odontologoId, fecha, ct))
            .Where(t => incluirCancelados || t.Estado != EstadoTurno.Cancelado)
            .OrderBy(t => t.Tipo == TipoTurno.Programado ? 0 : 1)
            .ThenBy(t => t.HoraInicio)
            .ThenBy(t => t.OrdenEntreTurno)
            .ToList();

        var nombres = await _perfiles.ObtenerNombresPacientesAsync(
            turnos.Where(t => t.PacienteId.HasValue).Select(t => t.PacienteId!.Value), ct);

        var items = turnos
            .Select(t => new TurnoAgendaDto(
                TurnoMapeo.ADto(t),
                NombreAMostrar(t, nombres),
                t.TienePacienteVinculado))
            .ToList();

        return new AgendaDiaDto(odontologoId, fecha, items);
    }

    private void VerificarPermiso(int odontologoId)
    {
        if (PermisosTurno.EsPersonal(_usuario))
            return;

        if (PermisosTurno.EsOdontologo(_usuario))
        {
            if (_usuario.OdontologoId != odontologoId)
                throw new AccesoDenegadoException("Solo podés ver tu propia agenda.");
            return;
        }

        throw new AccesoDenegadoException("No tenés permiso para ver agendas.");
    }

    private static string NombreAMostrar(Turno turno, IReadOnlyDictionary<int, string> nombres)
    {
        if (turno.PacienteId.HasValue && nombres.TryGetValue(turno.PacienteId.Value, out var nombre))
            return nombre;

        return turno.PacienteWalkInNombre ?? "Paciente sin nombre";
    }
}
