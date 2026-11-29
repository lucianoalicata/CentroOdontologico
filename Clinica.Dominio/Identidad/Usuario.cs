using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Identidad;

public class Usuario : EntidadConBorradoLogico
{
    public const int LongitudMaximaNombre = 100;
    public const int LongitudMaximaApellido = 100;
    public const int LongitudMaximaEmail = 200;
    public const int LongitudMaximaPasswordHash = 200;

    private readonly List<UsuarioRol> _roles = new();

    public string Nombre { get; private set; } = null!;
    public string Apellido { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public IReadOnlyCollection<UsuarioRol> Roles => _roles;

    protected Usuario() { }

    public Usuario(string nombre, string apellido, string email, string passwordHash, RolUsuario rolInicial)
    {
        Nombre = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        Apellido = Guard.Texto(apellido, LongitudMaximaApellido, "Apellido");
        Email = NormalizarEmail(email);
        PasswordHash = Guard.Texto(passwordHash, LongitudMaximaPasswordHash, "Contraseña");
        AsignarRol(rolInicial);
    }

    public bool TieneRol(RolUsuario rol) => _roles.Any(r => r.Rol == rol);

    public void AsignarRol(RolUsuario rol)
    {
        if (!Enum.IsDefined(rol))
            throw new DomainException("El rol no es válido.");
        if (TieneRol(rol)) return;
        _roles.Add(new UsuarioRol(rol));
    }

    public void QuitarRol(RolUsuario rol)
    {
        var existente = _roles.FirstOrDefault(r => r.Rol == rol);
        if (existente is null) return;
        if (_roles.Count == 1)
            throw new DomainException("El usuario debe conservar al menos un rol.");
        _roles.Remove(existente);
    }

    public void ActualizarDatosBasicos(string nombre, string apellido)
    {
        var nombreValido = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        var apellidoValido = Guard.Texto(apellido, LongitudMaximaApellido, "Apellido");
        Nombre = nombreValido;
        Apellido = apellidoValido;
    }

    public void CambiarEmail(string nuevoEmail) => Email = NormalizarEmail(nuevoEmail);

    public void CambiarPassword(string nuevoHash) =>
        PasswordHash = Guard.Texto(nuevoHash, LongitudMaximaPasswordHash, "Contraseña");

    private static string NormalizarEmail(string email)
    {
        var limpio = Guard.Texto(email, LongitudMaximaEmail, "Email").ToLowerInvariant();
        var partes = limpio.Split('@');
        if (partes.Length != 2 || partes[0].Length == 0 || !partes[1].Contains('.'))
            throw new DomainException("El email no tiene un formato válido.");
        return limpio;
    }
}