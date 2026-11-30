using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Reprograma un turno pendiente: crea el turno nuevo con las mismas reglas que una reserva
/// (franja libre, sin superposición para el paciente) y deja el original cancelado como
/// "Reprogramado", con referencias en ambos sentidos. Todo en una transacción.
/// - Personal: cualquier turno. Odontólogo: solo turnos de su agenda y dentro de ella.
/// </summary>
public class ReprogramarTurnoUseCase
{
    private readonly ITurnoRepository _turnos;
    private readonly ProgramarTurnoUseCase _programar;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;
    private readonly IEjecutorTransacciones _transacciones;
    private readonly IUnitOfWork _unitOfWork;

    public ReprogramarTurnoUseCase(
        ITurnoRepository turnos,
        ProgramarTurnoUseCase programar,
        IUsuarioActual usuario,
        IReloj reloj,
        IEjecutorTransacciones transacciones,
        IUnitOfWork unitOfWork)
    {
        _turnos = turnos;
        _programar = programar;
        _usuario = usuario;
        _reloj = reloj;
        _transacciones = transacciones;
        _unitOfWork = unitOfWork;
    }

    public async Task<TurnoDto> EjecutarAsync(int turnoId, ReprogramarTurnoDto dto, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var original = await _turnos.ObtenerPorIdAsync(turnoId, ct) ?? throw new NoEncontradoException("el turno");

        var esPersonal = PermisosTurno.EsPersonal(_usuario);
        if (!esPersonal && !(PermisosTurno.EsOdontologo(_usuario) && _usuario.OdontologoId == original.OdontologoId))
            throw new AccesoDenegadoException("No tenés permiso para reprogramar este turno.");

        if (original.Tipo != TipoTurno.Programado || original.Estado != EstadoTurno.Pendiente || original.PacienteId is null)
            throw new DomainException("Solo se reprograma un turno programado pendiente.");
        if (original.Fecha < DateOnly.FromDateTime(_reloj.AhoraEnClinica))
            throw new DomainException("No se puede reprogramar un turno de una fecha que ya pasó.");

        var programar = new ProgramarTurnoDto(
            dto.OdontologoId ?? original.OdontologoId,
            original.PacienteId.Value,
            dto.Fecha,
            dto.HoraInicio,
            string.IsNullOrWhiteSpace(dto.Motivo) ? original.Motivo : dto.Motivo,
            dto.Origen);

        return await _transacciones.EjecutarAsync(async () =>
        {
            // Se cancela primero para liberar su horario: el turno se puede correr unos minutos
            // sin chocar consigo mismo. Si el nuevo horario no es válido, la transacción se deshace.
            original.MarcarReprogramado(_usuario.UsuarioId);
            var creado = await _programar.EjecutarAsync(programar, ct);
            var nuevo = await _turnos.ObtenerPorIdAsync(creado.Id, ct) ?? throw new NoEncontradoException("el turno nuevo");

            original.AsignarTurnoReprogramado(nuevo.Id);
            nuevo.VincularTurnoOriginal(original.Id);
            await _unitOfWork.GuardarCambiosAsync(ct);

            return TurnoMapeo.ADto(nuevo);
        }, ct);
    }
}
