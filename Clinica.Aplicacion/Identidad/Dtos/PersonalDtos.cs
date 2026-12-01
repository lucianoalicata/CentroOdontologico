using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad.Dtos;

/// <summary>Integrante del personal con su rol y los datos de su perfil.</summary>
public record PersonalDto(
    int UsuarioId,
    string Nombre,
    string Apellido,
    string Email,
    IReadOnlyList<RolUsuario> Roles,
    int? OdontologoId,
    string? Matricula,
    string? Especialidad,
    int? SecretariaId,
    string? Legajo,
    bool Activo,
    DateTime? FechaBaja);

public record AltaOdontologoDto(
    string Nombre, string Apellido, string Email, string Password, string Matricula, string Especialidad);

public record AltaSecretariaDto(string Nombre, string Apellido, string Email, string Password, string Legajo);

public record RestablecerContrasenaDto(string PasswordNueva);
