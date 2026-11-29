using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales.Servicios;

/// <summary>
/// Afiliaciones de un paciente a obras sociales y su verificación. Un paciente tiene a lo
/// sumo una afiliación por obra social; si la dio de baja y vuelve, se reactiva la misma.
/// </summary>
public class AfiliacionService
{
    private readonly IAfiliacionRepository _afiliaciones;
    private readonly IObraSocialRepository _obrasSociales;
    private readonly IConsultaPacientesObrasSociales _pacientes;
    private readonly IVerificadorAfiliacion _verificador;
    private readonly IReloj _reloj;
    private readonly IUnitOfWork _unitOfWork;

    public AfiliacionService(
        IAfiliacionRepository afiliaciones,
        IObraSocialRepository obrasSociales,
        IConsultaPacientesObrasSociales pacientes,
        IVerificadorAfiliacion verificador,
        IReloj reloj,
        IUnitOfWork unitOfWork)
    {
        _afiliaciones = afiliaciones;
        _obrasSociales = obrasSociales;
        _pacientes = pacientes;
        _verificador = verificador;
        _reloj = reloj;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<AfiliacionDto>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default)
    {
        var afiliaciones = await _afiliaciones.ListarPorPacienteAsync(pacienteId, ct);
        var obrasSociales = (await _obrasSociales.ListarAsync(incluirInactivas: true, ct)).ToDictionary(o => o.Id);

        return afiliaciones
            .Where(a => obrasSociales.ContainsKey(a.ObraSocialId))
            .Select(a => ObrasSocialesMapeo.ADto(a, obrasSociales[a.ObraSocialId]))
            .OrderBy(a => a.ObraSocialNombre)
            .ToList();
    }

    public async Task<AfiliacionDto> RegistrarAsync(int pacienteId, RegistrarAfiliacionDto dto, CancellationToken ct = default)
    {
        Guard.IdValido(pacienteId, "Paciente");
        if (!await _pacientes.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");

        var obraSocial = await _obrasSociales.ObtenerPorIdAsync(dto.ObraSocialId, ct)
            ?? throw new NoEncontradoException("la obra social");

        var existente = await _afiliaciones.ObtenerDelPacienteIncluyendoInactivasAsync(pacienteId, obraSocial.Id, ct);
        if (existente is { Activo: true })
            throw new DomainException($"El paciente ya tiene una afiliación a {obraSocial.Nombre}.");

        Afiliacion afiliacion;
        if (existente is not null)
        {
            existente.Reincorporar(dto.NumeroAfiliado, dto.Plan);
            afiliacion = existente;
        }
        else
        {
            afiliacion = new Afiliacion(pacienteId, obraSocial.Id, dto.NumeroAfiliado, dto.Plan);
            await _afiliaciones.AgregarAsync(afiliacion, ct);
        }

        await _unitOfWork.GuardarCambiosAsync(ct);
        return ObrasSocialesMapeo.ADto(afiliacion, obraSocial);
    }

    public async Task<AfiliacionDto> ActualizarAsync(int afiliacionId, ActualizarAfiliacionDto dto, CancellationToken ct = default)
    {
        var (afiliacion, obraSocial) = await ObtenerConObraSocialAsync(afiliacionId, ct);
        afiliacion.Actualizar(dto.NumeroAfiliado, dto.Plan);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return ObrasSocialesMapeo.ADto(afiliacion, obraSocial);
    }

    public async Task DarDeBajaAsync(int afiliacionId, CancellationToken ct = default)
    {
        var (afiliacion, _) = await ObtenerConObraSocialAsync(afiliacionId, ct);
        afiliacion.Desactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
    }

    /// <summary>Consulta a la obra social y guarda el resultado con la fecha de la consulta.</summary>
    public async Task<AfiliacionDto> VerificarAsync(int afiliacionId, CancellationToken ct = default)
    {
        var (afiliacion, obraSocial) = await ObtenerConObraSocialAsync(afiliacionId, ct);

        var resultado = await _verificador.VerificarAsync(obraSocial.Codigo, afiliacion.NumeroAfiliado, ct);
        afiliacion.RegistrarVerificacion(resultado.Estado, _reloj.AhoraUtc, resultado.Detalle);

        await _unitOfWork.GuardarCambiosAsync(ct);
        return ObrasSocialesMapeo.ADto(afiliacion, obraSocial);
    }

    private async Task<(Afiliacion, ObraSocial)> ObtenerConObraSocialAsync(int afiliacionId, CancellationToken ct)
    {
        var afiliacion = await _afiliaciones.ObtenerPorIdAsync(afiliacionId, ct)
            ?? throw new NoEncontradoException("la afiliación");
        var obraSocial = await _obrasSociales.ObtenerPorIdIncluyendoInactivasAsync(afiliacion.ObraSocialId, ct)
            ?? throw new NoEncontradoException("la obra social");
        return (afiliacion, obraSocial);
    }
}
