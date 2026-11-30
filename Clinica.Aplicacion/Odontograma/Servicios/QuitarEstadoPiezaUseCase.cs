using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Quita un registro cargado por error en el odontograma inicial mientras está abierto.
/// El evolutivo no admite quitar registros (lo impide el dominio).
/// </summary>
public class QuitarEstadoPiezaUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;

    public QuitarEstadoPiezaUseCase(
        IOdontogramaRepository odontogramas,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork)
    {
        _odontogramas = odontogramas;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
    }

    public async Task<OdontogramaDto> EjecutarAsync(QuitarEstadoPiezaDto dto, CancellationToken ct = default)
    {
        PermisosOdontograma.ExigirOdontologo(_usuario);
        Guard.IdValido(dto.PacienteId, "Paciente");
        Guard.IdValido(dto.EstadoPiezaId, "Estado de la pieza");
        NotacionFdi.Validar(dto.CodigoFdi);

        var inicial = await _odontogramas.ObtenerPorPacienteYTipoAsync(dto.PacienteId, TipoOdontograma.Inicial, ct)
            ?? throw new NoEncontradoException("el odontograma inicial del paciente");

        inicial.QuitarEstadoPieza(dto.CodigoFdi, dto.EstadoPiezaId);
        await _unitOfWork.GuardarCambiosAsync(ct);

        return OdontogramaMapeo.OdontogramaADto(inicial, inicial);
    }
}
