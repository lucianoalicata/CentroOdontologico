using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Identidad;

public class PacientePerfil : EntidadConBorradoLogico
{
    public const int LongitudMaximaNombre = 100;
    public const int LongitudMaximaApellido = 100;
    public const int LongitudMaximaDni = 8;
    public const int LongitudMaximaTelefono = 30;
    public const int LongitudMaximaDomicilio = 200;

    public int? UsuarioId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Apellido { get; private set; } = null!;
    public string Dni { get; private set; } = null!;
    public string Telefono { get; private set; } = null!;
    public DateOnly FechaNacimiento { get; private set; }
    public string? Domicilio { get; private set; }

    public bool TieneCuentaWeb => UsuarioId.HasValue;

    protected PacientePerfil() { }

    public PacientePerfil(
        string nombre,
        string apellido,
        string dni,
        string telefono,
        DateOnly fechaNacimiento,
        string? domicilio = null,
        int? usuarioId = null)
    {
        Nombre = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        Apellido = Guard.Texto(apellido, LongitudMaximaApellido, "Apellido");
        Dni = NormalizarDni(dni);
        Telefono = Guard.Texto(telefono, LongitudMaximaTelefono, "Teléfono");
        FechaNacimiento = ValidarFechaNacimiento(fechaNacimiento);
        Domicilio = NormalizarDomicilio(domicilio);
        UsuarioId = usuarioId.HasValue ? Guard.IdValido(usuarioId.Value, "UsuarioId") : null;
    }

    public void ActualizarDatos(string nombre, string apellido, string telefono, DateOnly fechaNacimiento, string? domicilio = null)
    {
        // Se valida todo antes de asignar: si un dato es inválido, el paciente no queda a medias.
        var nombreValido = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        var apellidoValido = Guard.Texto(apellido, LongitudMaximaApellido, "Apellido");
        var telefonoValido = Guard.Texto(telefono, LongitudMaximaTelefono, "Teléfono");
        var fechaValida = ValidarFechaNacimiento(fechaNacimiento);
        var domicilioValido = NormalizarDomicilio(domicilio);

        Nombre = nombreValido;
        Apellido = apellidoValido;
        Telefono = telefonoValido;
        FechaNacimiento = fechaValida;
        Domicilio = domicilioValido;
    }

    public void VincularUsuario(int usuarioId)
    {
        if (UsuarioId.HasValue)
            throw new DomainException("El paciente ya tiene una cuenta vinculada.");
        UsuarioId = Guard.IdValido(usuarioId, "UsuarioId");
    }

    private static string? NormalizarDomicilio(string? domicilio) =>
        string.IsNullOrWhiteSpace(domicilio)
            ? null
            : Guard.LargoMaximo(domicilio.Trim(), LongitudMaximaDomicilio, "Domicilio");

    private static string NormalizarDni(string dni)
    {
        var limpio = Guard.NoVacio(dni, "DNI").Replace(".", "").Replace(" ", "");
        if (limpio.Length < 7 || limpio.Length > LongitudMaximaDni || !limpio.All(char.IsDigit))
            throw new DomainException("El DNI debe tener 7 u 8 dígitos.");
        return limpio;
    }

    private static DateOnly ValidarFechaNacimiento(DateOnly fecha)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        if (fecha > hoy)
            throw new DomainException("La fecha de nacimiento no puede ser futura.");
        return fecha;
    }
}