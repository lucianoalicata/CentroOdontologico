using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Acciones sobre un turno con control de pertenencia por rol:
/// - Personal (secretaría o administrador): sobre cualquier turno.
/// - Odontólogo: solo sobre los turnos de su agenda.
/// - Paciente: solo puede cancelar sus propios turnos.
/// Las reglas de estado (qué transición se permite desde qué estado) viven en la entidad Turno.
/// </summary>
public class AccionesTurnoService : IAccionesTurnoService
{
    private readonly ITurnoRepository _turnos;
    private readonly IConsultaPerfiles _perfiles;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;
    private readonly IUnitOfWork _unitOfWork;

    public AccionesTurnoService(
        ITurnoRepository turnos,
        IConsultaPerfiles perfiles,
        IUsuarioActual usuario,
        IReloj reloj,
        IUnitOfWork unitOfWork)
    {
        _turnos = turnos;
        _perfiles = perfiles;
        _usuario = usuario;
        _reloj = reloj;
        _unitOfWork = unitOfWork;
    }

    public async Task<TurnoDto> CancelarAsync(int turnoId, string motivo, CancellationToken ct = default)
    {
        var turno = await ObtenerAsync(turnoId, ct);
        VerificarPermiso(turno, permitePaciente: true);

        if (turno.Fecha < Hoy())
            throw new DomainException("No se puede cancelar un turno de una fecha que ya pasó. Si no vino, marcalo como ausente.");

        // El paciente cancela desde el portal con anticipación; el personal puede hacerlo siempre.
        if (!PermisosTurno.EsPersonal(_usuario) && !PermisosTurno.EsOdontologo(_usuario))
            ReglasReservaPaciente.ValidarCancelacion(turno.Inicio, _reloj.AhoraEnClinica);

        turno.Cancelar(motivo, _usuario.UsuarioId);
        return await GuardarAsync(turno, ct);
    }

    public async Task<TurnoDto> IniciarAsync(int turnoId, CancellationToken ct = default)
    {
        var turno = await ObtenerAsync(turnoId, ct);
        VerificarPermiso(turno);

        if (turno.Fecha != Hoy())
            throw new DomainException("Solo se puede iniciar la atención de un turno del día.");

        turno.Iniciar();
        return await GuardarAsync(turno, ct);
    }

    public async Task<TurnoDto> FinalizarAsync(int turnoId, CancellationToken ct = default)
    {
        var turno = await ObtenerAsync(turnoId, ct);
        VerificarPermiso(turno);

        turno.Finalizar();
        return await GuardarAsync(turno, ct);
    }

    public async Task<TurnoDto> RegistrarLlegadaAsync(int turnoId, CancellationToken ct = default)
    {
        var turno = await ObtenerAsync(turnoId, ct);
        VerificarPermiso(turno);

        if (turno.Fecha != Hoy())
            throw new DomainException("Solo se registra la llegada de un turno del día.");

        turno.RegistrarLlegada(TimeOnly.FromDateTime(_reloj.AhoraEnClinica));
        return await GuardarAsync(turno, ct);
    }

    public async Task<TurnoDto> MarcarAusenteAsync(int turnoId, CancellationToken ct = default)
    {
        var turno = await ObtenerAsync(turnoId, ct);
        VerificarPermiso(turno);

        if (turno.Fecha > Hoy())
            throw new DomainException("No se puede marcar como ausente un turno de una fecha futura.");

        turno.MarcarAusente();
        return await GuardarAsync(turno, ct);
    }

    public async Task<TurnoDto> VincularPacienteAsync(int turnoId, int pacienteId, CancellationToken ct = default)
    {
        var turno = await ObtenerAsync(turnoId, ct);
        VerificarPermiso(turno);

        Guard.IdValido(pacienteId, "Paciente");
        if (!await _perfiles.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");

        turno.VincularPaciente(pacienteId);
        return await GuardarAsync(turno, ct);
    }

    private async Task<Turno> ObtenerAsync(int turnoId, CancellationToken ct) =>
        await _turnos.ObtenerPorIdAsync(turnoId, ct) ?? throw new NoEncontradoException("el turno");

    private void VerificarPermiso(Turno turno, bool permitePaciente = false)
    {
        if (PermisosTurno.EsPersonal(_usuario))
            return;

        if (PermisosTurno.EsOdontologo(_usuario) && _usuario.OdontologoId == turno.OdontologoId)
            return;

        if (permitePaciente && PermisosTurno.EsPaciente(_usuario)
            && turno.PacienteId.HasValue && _usuario.PacienteId == turno.PacienteId)
            return;

        throw new AccesoDenegadoException("No tenés permiso para modificar este turno.");
    }

    private DateOnly Hoy() => DateOnly.FromDateTime(_reloj.AhoraEnClinica);

    private async Task<TurnoDto> GuardarAsync(Turno turno, CancellationToken ct)
    {
        await _unitOfWork.GuardarCambiosAsync(ct);
        return TurnoMapeo.ADto(turno);
    }
}
