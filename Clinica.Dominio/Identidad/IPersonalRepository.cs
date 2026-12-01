namespace Clinica.Dominio.Identidad;

/// <summary>
/// Persistencia del personal de la clínica (usuarios con perfil de odontólogo o de secretaría).
/// Las búsquedas incluyen a los dados de baja, para poder reactivarlos.
/// </summary>
public interface IPersonalRepository
{
    Task<Usuario?> ObtenerUsuarioIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default);
    Task<OdontologoPerfil?> ObtenerOdontologoIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default);
    Task<SecretariaPerfil?> ObtenerSecretariaIncluyendoInactivosAsync(int usuarioId, CancellationToken ct = default);

    /// <summary>True si la matrícula ya está registrada (incluidos los dados de baja).</summary>
    Task<bool> ExisteMatriculaAsync(string matricula, CancellationToken ct = default);

    /// <summary>True si el legajo ya está registrado (incluidos los dados de baja).</summary>
    Task<bool> ExisteLegajoAsync(string legajo, CancellationToken ct = default);

    Task AgregarOdontologoAsync(OdontologoPerfil perfil, CancellationToken ct = default);
    Task AgregarSecretariaAsync(SecretariaPerfil perfil, CancellationToken ct = default);
}
