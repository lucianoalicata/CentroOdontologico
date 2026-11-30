namespace Clinica.Aplicacion.Identidad.Dtos;

/// <summary>
/// Datos de la cuenta del paciente en el portal. Nombre, DNI, fecha de nacimiento y domicilio los
/// mantiene la clínica; el paciente cambia el teléfono, el email y la contraseña.
/// </summary>
public record MisDatosDto(
    string Nombre,
    string Apellido,
    string Dni,
    DateOnly FechaNacimiento,
    string? Domicilio,
    string Telefono,
    string Email);

/// <param name="PasswordActual">Obligatoria solo si cambia el email.</param>
public record ActualizarContactoDto(string Telefono, string Email, string? PasswordActual = null);

public record CambiarContrasenaDto(string PasswordActual, string PasswordNueva);
