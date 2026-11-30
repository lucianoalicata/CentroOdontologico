using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Registra el estado de una pieza (y superficie opcional) en el odontograma Inicial o Evolutivo.
/// Solo odontólogo; admite vínculo opcional a una entrada de historia clínica. El evolutivo
/// recién admite registros cuando el inicial del paciente está cerrado.
/// </summary>
public class RegistrarEstadoPiezaUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IConsultaPacientesOdontograma _pacientes;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;

    public RegistrarEstadoPiezaUseCase(
        IOdontogramaRepository odontogramas,
        IConsultaPacientesOdontograma pacientes,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork)
    {
        _odontogramas = odontogramas;
        _pacientes = pacientes;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
    }

    public async Task<OdontogramaDto> EjecutarAsync(
        RegistrarEstadoPiezaDto dto,
        CancellationToken ct = default)
    {
        PermisosOdontograma.ExigirOdontologo(_usuario);
        Guard.IdValido(dto.PacienteId, "Paciente");
        Guard.IdValido(dto.CondicionDentalId, "Condición dental");
        NotacionFdi.Validar(dto.CodigoFdi);

        if (!Enum.IsDefined(dto.TipoOdontograma))
            throw new DomainException("El tipo de odontograma no es válido.");

        if (!await _pacientes.ExistePacienteActivoAsync(dto.PacienteId, ct))
            throw new NoEncontradoException("el paciente");

        if (dto.EntradaHistoriaClinicaId.HasValue
            && !await _pacientes.ExisteEntradaDelPacienteAsync(dto.EntradaHistoriaClinicaId.Value, dto.PacienteId, ct))
            throw new DomainException("La entrada de historia clínica no pertenece a este paciente.");

        var condicion = await _odontogramas.ObtenerCondicionPorIdAsync(dto.CondicionDentalId, ct)
            ?? throw new NoEncontradoException("la condición dental");

        var inicial = await _odontogramas.ObtenerPorPacienteYTipoAsync(
            dto.PacienteId, TipoOdontograma.Inicial, ct);
        var odontograma = dto.TipoOdontograma == TipoOdontograma.Inicial
            ? inicial
            : await _odontogramas.ObtenerPorPacienteYTipoAsync(dto.PacienteId, TipoOdontograma.Evolutivo, ct);
        var esNuevo = odontograma is null;

        odontograma ??= dto.TipoOdontograma == TipoOdontograma.Inicial
            ? OdontogramaEntidad.CrearInicial(dto.PacienteId)
            : OdontogramaEntidad.CrearEvolutivo(dto.PacienteId);
        if (dto.TipoOdontograma == TipoOdontograma.Inicial)
            inicial = odontograma;

        var motivo = odontograma.MotivoDeSoloLectura(inicialCerrado: inicial?.EstaCerrado == true);
        if (motivo is not null)
            throw new DomainException(motivo);

        odontograma.RegistrarEstadoPieza(
            dto.CodigoFdi,
            condicion,
            dto.Etapa,
            dto.Superficie,
            dto.Observaciones,
            dto.EntradaHistoriaClinicaId);

        if (esNuevo)
            await _odontogramas.AgregarAsync(odontograma, ct);

        await _unitOfWork.GuardarCambiosAsync(ct);
        return OdontogramaMapeo.OdontogramaADto(odontograma, inicial);
    }
}