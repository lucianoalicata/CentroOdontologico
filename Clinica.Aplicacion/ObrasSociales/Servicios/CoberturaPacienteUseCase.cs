using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.ObrasSociales.Dtos;

namespace Clinica.Aplicacion.ObrasSociales.Servicios;

/// <summary>Obras sociales del paciente que inició sesión (portal), con el estado de verificación.</summary>
public class CoberturaPacienteUseCase
{
    private readonly AfiliacionService _afiliaciones;
    private readonly IUsuarioActual _usuario;

    public CoberturaPacienteUseCase(AfiliacionService afiliaciones, IUsuarioActual usuario)
    {
        _afiliaciones = afiliaciones;
        _usuario = usuario;
    }

    public Task<IReadOnlyList<AfiliacionDto>> EjecutarAsync(CancellationToken ct = default) =>
        _afiliaciones.ListarPorPacienteAsync(PermisosPaciente.ExigirPacienteActual(_usuario), ct);
}
