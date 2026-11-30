using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Identidad;

public class PacientePerfil : EntidadConBorradoLogico
{
    public const int LongitudMaximaNombre = 100;
    public const int LongitudMaximaApellido = 100;
    public const int LongitudMaximaDni = 8;
    public const int LongitudMaximaTelefono = 30;
    public const int LongitudMaximaDomicilio = 200;

    /// <summary>Tope de edad para detectar fechas de nacimiento mal cargadas (por ejemplo, 1026 en lugar de 2026).</summary>
    public const int EdadMaximaAnios = 120;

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
        DateOnly hoy,
        string? domicilio = null,
        int? usuarioId = null)
    {
        Nombre = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        Apellido = Guard.Texto(apellido, LongitudMaximaApellido, "Apellido");
        Dni = NormalizarDni(dni);
        Telefono = Guard.Texto(telefono, LongitudMaximaTelefono, "Teléfono");
        FechaNacimiento = ValidarFechaNacimiento(fechaNacimiento, hoy);
        Domicilio = NormalizarDomicilio(domicilio);
        UsuarioId = usuarioId.HasValue ? Guard.IdValido(usuarioId.Value, "UsuarioId") : null;
    }

    /// <param name="hoy">Fecha actual en la zona horaria de la clínica (la da el reloj de la aplicación).</param>
    public void ActualizarDatos(
        string nombre, string apellido, string telefono, DateOnly fechaNacimiento, DateOnly hoy, string? domicilio = null)
    {
        // Se valida todo antes de asignar: si un dato es inválido, el paciente no queda a medias.
        var nombreValido = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        var apellidoValido = Guard.Texto(apellido, LongitudMaximaApellido, "Apellido");
        var telefonoValido = Guard.Texto(telefono, LongitudMaximaTelefono, "Teléfono");
        var fechaValida = ValidarFechaNacimiento(fechaNacimiento, hoy);
        var domicilioValido = NormalizarDomicilio(domicilio);

        Nombre = nombreValido;
        Apellido = apellidoValido;
        Telefono = telefonoValido;
        FechaNacimiento = fechaValida;
        Domicilio = domicilioValido;
    }

    /// <summary>
    /// Cambia solo el teléfono de contacto. Es lo que el paciente puede actualizar desde el portal;
    /// el resto de la ficha lo mantiene la clínica.
    /// </summary>
    public void ActualizarTelefono(string telefono) =>
        Telefono = Guard.Texto(telefono, LongitudMaximaTelefono, "Teléfono");

    /// <summary>
    /// Confirma que quien crea una cuenta es el titular de la ficha: además del DNI, la fecha de
    /// nacimiento debe coincidir con la registrada por la clínica.
    /// </summary>
    public bool CoincideIdentidad(DateOnly fechaNacimiento) => FechaNacimiento == fechaNacimiento;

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

    private static DateOnly ValidarFechaNacimiento(DateOnly fecha, DateOnly hoy)
    {
        if (fecha > hoy)
            throw new DomainException("La fecha de nacimiento no puede ser futura.");
        if (fecha < hoy.AddYears(-EdadMaximaAnios))
            throw new DomainException(
                $"La fecha de nacimiento no es válida: el paciente tendría más de {EdadMaximaAnios} años.");
        return fecha;
    }
}