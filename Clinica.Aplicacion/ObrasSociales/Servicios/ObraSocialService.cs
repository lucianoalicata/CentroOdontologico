using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales.Servicios;

/// <summary>Alta, edición, baja y consulta de las obras sociales con las que trabaja la clínica.</summary>
public class ObraSocialService
{
    private readonly IObraSocialRepository _obrasSociales;
    private readonly IUnitOfWork _unitOfWork;

    public ObraSocialService(IObraSocialRepository obrasSociales, IUnitOfWork unitOfWork)
    {
        _obrasSociales = obrasSociales;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ObraSocialDto>> ListarAsync(bool incluirInactivas, CancellationToken ct = default) =>
        (await _obrasSociales.ListarAsync(incluirInactivas, ct)).Select(ObrasSocialesMapeo.ADto).ToList();

    public async Task<ObraSocialDto> ObtenerAsync(int id, CancellationToken ct = default) =>
        ObrasSocialesMapeo.ADto(await ObtenerIncluyendoInactivasAsync(id, ct));

    /// <summary>Si el código pertenece a una obra social dada de baja, se la reactiva con los datos nuevos.</summary>
    public async Task<ObraSocialDto> CrearAsync(CrearObraSocialDto dto, CancellationToken ct = default)
    {
        var codigo = Guard.NoVacio(dto.Codigo, "Código");
        var existente = await _obrasSociales.ObtenerPorCodigoIncluyendoInactivasAsync(codigo, ct);

        if (existente is not null)
        {
            if (existente.Activo)
                throw new DomainException($"Ya existe una obra social con el código {existente.Codigo}.");

            existente.Actualizar(dto.Nombre, dto.Modalidad, dto.PorcentajeCobertura, dto.UrlPortal);
            existente.Reactivar();
            await _unitOfWork.GuardarCambiosAsync(ct);
            return ObrasSocialesMapeo.ADto(existente);
        }

        var obraSocial = new ObraSocial(codigo, dto.Nombre, dto.Modalidad, dto.PorcentajeCobertura, dto.UrlPortal);
        await _obrasSociales.AgregarAsync(obraSocial, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return ObrasSocialesMapeo.ADto(obraSocial);
    }

    public async Task<ObraSocialDto> ActualizarAsync(int id, ActualizarObraSocialDto dto, CancellationToken ct = default)
    {
        var obraSocial = await _obrasSociales.ObtenerPorIdAsync(id, ct) ?? throw new NoEncontradoException("la obra social");
        obraSocial.Actualizar(dto.Nombre, dto.Modalidad, dto.PorcentajeCobertura, dto.UrlPortal);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return ObrasSocialesMapeo.ADto(obraSocial);
    }

    public async Task DarDeBajaAsync(int id, CancellationToken ct = default)
    {
        var obraSocial = await _obrasSociales.ObtenerPorIdAsync(id, ct) ?? throw new NoEncontradoException("la obra social");
        obraSocial.Desactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
    }

    public async Task<ObraSocialDto> ReactivarAsync(int id, CancellationToken ct = default)
    {
        var obraSocial = await ObtenerIncluyendoInactivasAsync(id, ct);
        obraSocial.Reactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
        return ObrasSocialesMapeo.ADto(obraSocial);
    }

    private async Task<ObraSocial> ObtenerIncluyendoInactivasAsync(int id, CancellationToken ct) =>
        await _obrasSociales.ObtenerPorIdIncluyendoInactivasAsync(id, ct) ?? throw new NoEncontradoException("la obra social");
}
