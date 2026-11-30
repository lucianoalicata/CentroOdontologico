using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Cierra el odontograma inicial de un paciente, dejándolo inmutable.
/// </summary>
public class CerrarOdontogramaInicialUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReloj _reloj;

    public CerrarOdontogramaInicialUseCase(
        IOdontogramaRepository odontogramas,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork,
        IReloj reloj)
    {
        _odontogramas = odontogramas;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
        _reloj = reloj;
    }

    public async Task<OdontogramaDto> EjecutarAsync(
        CerrarOdontogramaInicialDto dto,
        CancellationToken ct = default)
    {
        var usuarioId = PermisosOdontograma.ExigirOdontologo(_usuario);
        Guard.IdValido(dto.PacienteId, "Paciente");

        var odontograma = await _odontogramas.ObtenerPorPacienteYTipoAsync(
            dto.PacienteId, TipoOdontograma.Inicial, ct)
            ?? throw new NoEncontradoException("el odontograma inicial del paciente");

        odontograma.Cerrar(usuarioId, _reloj.AhoraUtc);
        await _unitOfWork.GuardarCambiosAsync(ct);

        return OdontogramaMapeo.OdontogramaADto(odontograma, odontograma);
    }
}