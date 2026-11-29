using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Servicios;

/// <summary>
/// Devuelve el historial cronológico de estados registrados para una pieza FDI de un paciente
/// a través de sus odontogramas.
/// </summary>
public class ObtenerHistorialPiezaUseCase
{
    private readonly IOdontogramaRepository _odontogramas;
    private readonly IConsultaPacientesOdontograma _pacientes;
    private readonly IUsuarioActual _usuario;

    public ObtenerHistorialPiezaUseCase(
        IOdontogramaRepository odontogramas,
        IConsultaPacientesOdontograma pacientes,
        IUsuarioActual usuario)
    {
        _odontogramas = odontogramas;
        _pacientes = pacientes;
        _usuario = usuario;
    }

    public async Task<IReadOnlyList<HistorialPiezaItemDto>> EjecutarAsync(
        int pacienteId,
        int codigoFdi,
        CancellationToken ct = default)
    {
        PermisosOdontograma.ExigirConsulta(_usuario);
        Guard.IdValido(pacienteId, "Paciente");
        NotacionFdi.Validar(codigoFdi);

        if (!await _pacientes.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");

        var odontogramas = await _odontogramas.ListarPorPacienteAsync(pacienteId, ct);

        return odontogramas
            .SelectMany(o => o.Piezas
                .Where(p => p.CodigoFdi == codigoFdi)
                .SelectMany(p => p.Estados.Select(e => new HistorialPiezaItemDto(
                    e.Id,
                    o.Tipo,
                    e.CondicionDentalId,
                    e.CondicionCodigo,
                    e.CondicionNombre,
                    e.Superficie,
                    e.Etapa,
                    e.Observaciones,
                    e.EntradaHistoriaClinicaId,
                    e.FechaCreacion))))
            .OrderByDescending(x => x.FechaRegistro)
            .ThenByDescending(x => x.EstadoPiezaId)
            .ToList();
    }
}