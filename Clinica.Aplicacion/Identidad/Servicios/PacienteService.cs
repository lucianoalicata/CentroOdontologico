// Clinica.Aplicacion/Identidad/Servicios/PacienteService.cs
using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad.Servicios;

public class PacienteService : IPacienteService
{
    private readonly IPacienteRepository _pacientes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConsultaTurnosPaciente _turnos;
    private readonly IReloj _reloj;

    public PacienteService(
        IPacienteRepository pacientes,
        IUnitOfWork unitOfWork,
        IConsultaTurnosPaciente turnos,
        IReloj reloj)
    {
        _pacientes = pacientes;
        _unitOfWork = unitOfWork;
        _turnos = turnos;
        _reloj = reloj;
    }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.AhoraEnClinica);

    public async Task<PacienteDto> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        var paciente = await _pacientes.ObtenerPorIdAsync(id, ct)
            ?? throw new NoEncontradoException("paciente");

        return RegistrarPacienteUseCase.MapearADto(paciente);
    }

    public async Task<ResultadoPaginado<PacienteDto>> BuscarPaginadoAsync(
        string? filtro, bool inactivos, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        var resultado = await _pacientes.BuscarPaginadoAsync(filtro, inactivos, pageIndex, pageSize, ct);
        var itemsDto = resultado.Items.Select(RegistrarPacienteUseCase.MapearADto).ToList();

        return new ResultadoPaginado<PacienteDto>(
            itemsDto,
            resultado.TotalItems,
            resultado.PageIndex,
            resultado.PageSize);
    }

    public async Task<PacienteDto> ActualizarAsync(int id, ActualizarPacienteDto dto, CancellationToken ct = default)
    {
        var paciente = await _pacientes.ObtenerPorIdAsync(id, ct)
            ?? throw new NoEncontradoException("paciente");

        paciente.ActualizarDatos(dto.Nombre, dto.Apellido, dto.Telefono, dto.FechaNacimiento, Hoy, dto.Domicilio);
        await _unitOfWork.GuardarCambiosAsync(ct);

        return RegistrarPacienteUseCase.MapearADto(paciente);
    }

    /// <summary>
    /// Da de baja al paciente (borrado lógico: su historia y su cuenta se conservan).
    /// No se permite si tiene turnos en agenda, para que no queden turnos de un paciente inactivo.
    /// </summary>
    public async Task DarDeBajaAsync(int id, CancellationToken ct = default)
    {
        var paciente = await _pacientes.ObtenerPorIdAsync(id, ct)
            ?? throw new NoEncontradoException("paciente");

        var turnosPendientes = await _turnos.ContarTurnosPendientesAsync(id, Hoy, ct);
        if (turnosPendientes > 0)
            throw new DomainException(turnosPendientes == 1
                ? "El paciente tiene un turno pendiente. Cancelalo antes de darlo de baja."
                : $"El paciente tiene {turnosPendientes} turnos pendientes. Cancelalos antes de darlo de baja.");

        paciente.Desactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
    }

    public async Task<PacienteDto> ReactivarAsync(int id, CancellationToken ct = default)
    {
        var paciente = await _pacientes.ObtenerPorIdIncluyendoInactivosAsync(id, ct)
            ?? throw new NoEncontradoException("paciente");

        paciente.Reactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);

        return RegistrarPacienteUseCase.MapearADto(paciente);
    }
}