using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Detalle de un turno, con el nombre del paciente a mostrar. Lo usa la pantalla de atención.
/// - Personal (secretaría o administrador): cualquier turno.
/// - Odontólogo: solo los de su agenda.
/// - Paciente: solo los propios.
/// </summary>
public class ObtenerTurnoUseCase
{
    private readonly ITurnoRepository _turnos;
    private readonly IConsultaPerfiles _perfiles;
    private readonly IUsuarioActual _usuario;

    public ObtenerTurnoUseCase(ITurnoRepository turnos, IConsultaPerfiles perfiles, IUsuarioActual usuario)
    {
        _turnos = turnos;
        _perfiles = perfiles;
        _usuario = usuario;
    }

    public async Task<TurnoAgendaDto> EjecutarAsync(int turnoId, CancellationToken ct = default)
    {
        Guard.IdValido(turnoId, "Turno");
        var turno = await _turnos.ObtenerPorIdAsync(turnoId, ct) ?? throw new NoEncontradoException("el turno");
        VerificarPermiso(turno);

        var nombres = turno.PacienteId.HasValue
            ? await _perfiles.ObtenerNombresPacientesAsync(new[] { turno.PacienteId.Value }, ct)
            : new Dictionary<int, string>();

        return TurnoMapeo.AAgendaDto(turno, nombres);
    }

    private void VerificarPermiso(Turno turno)
    {
        if (PermisosTurno.EsPersonal(_usuario))
            return;

        if (PermisosTurno.EsOdontologo(_usuario) && _usuario.OdontologoId == turno.OdontologoId)
            return;

        if (PermisosTurno.EsPaciente(_usuario) && turno.PacienteId.HasValue && _usuario.PacienteId == turno.PacienteId)
            return;

        throw new AccesoDenegadoException("No tenés permiso para ver este turno.");
    }
}
