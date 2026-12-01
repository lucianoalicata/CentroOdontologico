using Clinica.Aplicacion.Identidad.Dtos;

namespace Clinica.Aplicacion.Identidad.Puertos;

/// <summary>Lecturas del personal y de su actividad en otros módulos (Turnos), solo por Id.</summary>
public interface IConsultaPersonal
{
    /// <summary>Personal (odontólogos, secretarías y administradores), activo o dado de baja.</summary>
    Task<IReadOnlyList<PersonalDto>> ListarAsync(bool inactivos, CancellationToken ct = default);

    Task<PersonalDto?> ObtenerAsync(int usuarioId, CancellationToken ct = default);

    /// <summary>Turnos pendientes del odontólogo desde la fecha indicada (inclusive).</summary>
    Task<int> ContarTurnosPendientesAsync(int odontologoId, DateOnly desde, CancellationToken ct = default);
}
