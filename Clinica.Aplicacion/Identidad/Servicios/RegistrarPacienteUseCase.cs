using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad.Servicios;

public class RegistrarPacienteUseCase
{
    private readonly IPacienteRepository _pacientes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReloj _reloj;

    public RegistrarPacienteUseCase(IPacienteRepository pacientes, IUnitOfWork unitOfWork, IReloj reloj)
    {
        _pacientes = pacientes;
        _unitOfWork = unitOfWork;
        _reloj = reloj;
    }

    /// <summary>
    /// Registra un paciente. Si el DNI corresponde a un paciente dado de baja, lo reactiva con
    /// los datos nuevos en lugar de duplicarlo (el DNI es único en el padrón).
    /// </summary>
    public async Task<PacienteDto> EjecutarAsync(RegistrarPacienteDto dto, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);
        var nuevo = new PacientePerfil(
            dto.Nombre,
            dto.Apellido,
            dto.Dni,
            dto.Telefono,
            dto.FechaNacimiento,
            hoy,
            dto.Domicilio);

        var existente = await _pacientes.ObtenerPorDniIncluyendoInactivosAsync(nuevo.Dni, ct);

        if (existente is not null)
        {
            if (existente.Activo)
                throw new DomainException($"Ya existe un paciente activo registrado con el DNI {nuevo.Dni}.");

            existente.Reactivar();
            existente.ActualizarDatos(
                dto.Nombre,
                dto.Apellido,
                dto.Telefono,
                dto.FechaNacimiento,
                hoy,
                dto.Domicilio);

            await _unitOfWork.GuardarCambiosAsync(ct);
            return MapearADto(existente);
        }

        await _pacientes.AgregarAsync(nuevo, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);

        return MapearADto(nuevo);
    }

    internal static PacienteDto MapearADto(PacientePerfil p) =>
        new(p.Id, p.Nombre, p.Apellido, p.Dni, p.Telefono, p.FechaNacimiento, p.Domicilio, p.TieneCuentaWeb, p.Activo,
            p.FechaBaja);
}