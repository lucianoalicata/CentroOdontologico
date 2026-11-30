using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Disponibilidad semanal de los odontólogos. La secretaría y el administrador gestionan la de
/// cualquier profesional; un odontólogo, solo la propia. Las franjas de un mismo profesional no
/// se solapan. Dar de baja una franja no afecta los turnos ya reservados: solo deja de ofrecerla.
/// </summary>
public class HorariosService
{
    private readonly IHorarioDisponibleRepository _horarios;
    private readonly IConsultaPerfiles _perfiles;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;

    public HorariosService(
        IHorarioDisponibleRepository horarios,
        IConsultaPerfiles perfiles,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork)
    {
        _horarios = horarios;
        _perfiles = perfiles;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<HorarioDisponibleDto>> ListarAsync(int odontologoId, CancellationToken ct = default)
    {
        Guard.IdValido(odontologoId, "Odontólogo");
        var horarios = await _horarios.ListarPorOdontologoAsync(odontologoId, ct);
        return horarios.Select(ADto).ToList();
    }

    public async Task<HorarioDisponibleDto> CrearAsync(int odontologoId, GuardarHorarioDto dto, CancellationToken ct = default)
    {
        ExigirPermiso(odontologoId);
        if (!await _perfiles.ExisteOdontologoActivoAsync(odontologoId, ct))
            throw new NoEncontradoException("el odontólogo");

        var nuevo = new HorarioDisponible(
            odontologoId,
            dto.DiaSemana,
            TurnoMapeo.LeerHora(dto.HoraInicio, "La hora de inicio"),
            TurnoMapeo.LeerHora(dto.HoraFin, "La hora de fin"),
            dto.DuracionTurnoMinutos);

        nuevo.ValidarQueNoSeSolapaCon(await _horarios.ListarPorOdontologoAsync(odontologoId, ct));

        await _horarios.AgregarAsync(nuevo, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return ADto(nuevo);
    }

    public async Task<HorarioDisponibleDto> ActualizarAsync(
        int odontologoId, int horarioId, GuardarHorarioDto dto, CancellationToken ct = default)
    {
        var horario = await ObtenerPropioAsync(odontologoId, horarioId, ct);

        horario.Actualizar(
            dto.DiaSemana,
            TurnoMapeo.LeerHora(dto.HoraInicio, "La hora de inicio"),
            TurnoMapeo.LeerHora(dto.HoraFin, "La hora de fin"),
            dto.DuracionTurnoMinutos);
        horario.ValidarQueNoSeSolapaCon(await _horarios.ListarPorOdontologoAsync(odontologoId, ct));

        await _unitOfWork.GuardarCambiosAsync(ct);
        return ADto(horario);
    }

    public async Task EliminarAsync(int odontologoId, int horarioId, CancellationToken ct = default)
    {
        var horario = await ObtenerPropioAsync(odontologoId, horarioId, ct);
        horario.Desactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
    }

    private async Task<HorarioDisponible> ObtenerPropioAsync(int odontologoId, int horarioId, CancellationToken ct)
    {
        ExigirPermiso(odontologoId);
        Guard.IdValido(horarioId, "Horario");

        var horario = await _horarios.ObtenerPorIdAsync(horarioId, ct);
        if (horario is null || horario.OdontologoId != odontologoId)
            throw new NoEncontradoException("el horario");
        return horario;
    }

    private void ExigirPermiso(int odontologoId)
    {
        Guard.IdValido(odontologoId, "Odontólogo");
        if (PermisosTurno.EsPersonal(_usuario))
            return;
        if (PermisosTurno.EsOdontologo(_usuario) && _usuario.OdontologoId == odontologoId)
            return;
        throw new AccesoDenegadoException("Solo podés modificar tu propia disponibilidad.");
    }

    private static HorarioDisponibleDto ADto(HorarioDisponible h) => new(
        h.Id, h.OdontologoId, h.DiaSemana,
        TurnoMapeo.AHoraTexto(h.HoraInicio), TurnoMapeo.AHoraTexto(h.HoraFin), h.DuracionTurnoMinutos);
}
