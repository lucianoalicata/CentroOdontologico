using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Configuracion;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Configuracion;

public record DatosClinicaDto(string Nombre, string? Telefono, string? Direccion, string? Email, string? Cuit);

/// <summary>
/// Datos institucionales de la clínica. Los lee cualquier usuario con sesión (encabezan los
/// documentos, también los del portal); solo el administrador los modifica.
/// </summary>
public class DatosClinicaService
{
    private readonly IDatosClinicaRepository _repositorio;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;

    public DatosClinicaService(IDatosClinicaRepository repositorio, IUsuarioActual usuario, IUnitOfWork unitOfWork)
    {
        _repositorio = repositorio;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
    }

    public async Task<DatosClinicaDto> ObtenerAsync(CancellationToken ct = default) =>
        ADto(await _repositorio.ObtenerAsync(ct) ?? DatosClinica.Predeterminados());

    public async Task<DatosClinicaDto> ActualizarAsync(DatosClinicaDto dto, CancellationToken ct = default)
    {
        if (!_usuario.TieneRol(nameof(RolUsuario.Administrador)))
            throw new AccesoDenegadoException("Solo el administrador modifica los datos de la clínica.");
        ArgumentNullException.ThrowIfNull(dto);

        var datos = await _repositorio.ObtenerAsync(ct);
        if (datos is null)
        {
            datos = new DatosClinica(dto.Nombre, dto.Telefono, dto.Direccion, dto.Email, dto.Cuit);
            await _repositorio.AgregarAsync(datos, ct);
        }
        else
        {
            datos.Actualizar(dto.Nombre, dto.Telefono, dto.Direccion, dto.Email, dto.Cuit);
        }

        await _unitOfWork.GuardarCambiosAsync(ct);
        return ADto(datos);
    }

    private static DatosClinicaDto ADto(DatosClinica d) => new(d.Nombre, d.Telefono, d.Direccion, d.Email, d.Cuit);
}
