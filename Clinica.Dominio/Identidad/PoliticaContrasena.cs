using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Identidad;

/// <summary>
/// Requisitos de una contraseña elegida por el usuario: al menos 8 caracteres, con letras y números.
/// Se valida antes de hashearla, porque el hash ya no permite revisarla.
/// </summary>
public static class PoliticaContrasena
{
    public const int LongitudMinima = 8;
    public const int LongitudMaxima = 100;

    public static string Validar(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < LongitudMinima)
            throw new DomainException($"La contraseña debe tener al menos {LongitudMinima} caracteres.");
        if (password.Length > LongitudMaxima)
            throw new DomainException($"La contraseña no puede superar los {LongitudMaxima} caracteres.");
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new DomainException("La contraseña debe combinar letras y números.");
        return password;
    }
}
