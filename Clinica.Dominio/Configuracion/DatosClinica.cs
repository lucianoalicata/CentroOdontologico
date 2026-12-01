using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Configuracion;

/// <summary>
/// Datos institucionales de la clínica (registro único). Se muestran en los documentos
/// imprimibles, las planillas y los recordatorios. Mientras el administrador no los cargue, se usan
/// los predeterminados.
/// </summary>
public class DatosClinica : Entidad
{
    public const int LongitudMaximaNombre = 150;
    public const int LongitudMaximaTelefono = 30;
    public const int LongitudMaximaDireccion = 200;
    public const int LongitudMaximaEmail = 200;
    public const int LongitudCuit = 13; // "30-12345678-9"
    public const string NombrePredeterminado = "Centro Odontológico";

    public string Nombre { get; private set; } = null!;
    public string? Telefono { get; private set; }
    public string? Direccion { get; private set; }
    public string? Email { get; private set; }
    /// <summary>CUIT con guiones (XX-XXXXXXXX-X), validado con su dígito verificador.</summary>
    public string? Cuit { get; private set; }

    protected DatosClinica() { }

    public DatosClinica(string nombre, string? telefono, string? direccion, string? email, string? cuit) =>
        Actualizar(nombre, telefono, direccion, email, cuit);

    public static DatosClinica Predeterminados() => new(NombrePredeterminado, null, null, null, null);

    public void Actualizar(string nombre, string? telefono, string? direccion, string? email, string? cuit)
    {
        // Se valida todo antes de asignar.
        var nombreValido = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre de la clínica");
        var telefonoValido = Opcional(telefono, LongitudMaximaTelefono, "Teléfono");
        var direccionValida = Opcional(direccion, LongitudMaximaDireccion, "Dirección");
        var emailValido = NormalizarEmail(email);
        var cuitValido = NormalizarCuit(cuit);

        Nombre = nombreValido;
        Telefono = telefonoValido;
        Direccion = direccionValida;
        Email = emailValido;
        Cuit = cuitValido;
    }

    private static string? Opcional(string? valor, int maximo, string campo) =>
        string.IsNullOrWhiteSpace(valor) ? null : Guard.Texto(valor, maximo, campo);

    private static string? NormalizarEmail(string? email)
    {
        var limpio = Opcional(email, LongitudMaximaEmail, "Email")?.ToLowerInvariant();
        if (limpio is null) return null;
        var partes = limpio.Split('@');
        if (partes.Length != 2 || partes[0].Length == 0 || !partes[1].Contains('.'))
            throw new DomainException("El email de la clínica no tiene un formato válido.");
        return limpio;
    }

    /// <summary>
    /// Acepta el CUIT con o sin guiones y lo devuelve como XX-XXXXXXXX-X. Verifica el dígito
    /// verificador (módulo 11).
    /// </summary>
    public static string? NormalizarCuit(string? cuit)
    {
        if (string.IsNullOrWhiteSpace(cuit)) return null;
        var digitos = new string(cuit.Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray());
        if (digitos.Length != 11 || !digitos.All(char.IsAsciiDigit))
            throw new DomainException("El CUIT debe tener 11 dígitos.");

        int[] pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        var suma = pesos.Select((p, i) => p * (digitos[i] - '0')).Sum();
        var verificador = 11 - suma % 11;
        verificador = verificador == 11 ? 0 : verificador;
        if (verificador == 10 || verificador != digitos[10] - '0')
            throw new DomainException("El CUIT no es válido: revisá el dígito verificador.");

        return $"{digitos[..2]}-{digitos[2..10]}-{digitos[10]}";
    }
}
