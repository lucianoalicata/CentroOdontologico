using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad.Servicios;

/// <summary>
/// "Mis datos" del portal: consulta y cambios de contacto y contraseña de la cuenta de la sesión.
/// Los cambios sensibles (email y contraseña) exigen la contraseña actual.
/// </summary>
public class MisDatosService
{
    public const string MensajeContrasenaIncorrecta = "La contraseña actual no es correcta.";

    private readonly IUsuarioRepository _usuarios;
    private readonly IPacienteRepository _pacientes;
    private readonly IPasswordHasher _hasher;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unitOfWork;

    public MisDatosService(
        IUsuarioRepository usuarios,
        IPacienteRepository pacientes,
        IPasswordHasher hasher,
        IUsuarioActual usuario,
        IUnitOfWork unitOfWork)
    {
        _usuarios = usuarios;
        _pacientes = pacientes;
        _hasher = hasher;
        _usuario = usuario;
        _unitOfWork = unitOfWork;
    }

    public async Task<MisDatosDto> ObtenerAsync(CancellationToken ct = default)
    {
        var (cuenta, ficha) = await CargarAsync(ct);
        return ADto(cuenta, ficha);
    }

    public async Task<MisDatosDto> ActualizarContactoAsync(ActualizarContactoDto dto, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var (cuenta, ficha) = await CargarAsync(ct);

        // Se valida todo antes de modificar: un dato inválido no deja la cuenta a medias.
        var emailAnterior = cuenta.Email;
        ficha.ActualizarTelefono(dto.Telefono);
        cuenta.CambiarEmail(dto.Email);

        if (cuenta.Email != emailAnterior)
        {
            ExigirContrasena(cuenta, dto.PasswordActual);
            if (await _usuarios.ExisteEmailAsync(cuenta.Email, ct))
                throw new DomainException("Ya existe una cuenta con ese email.");
        }

        await _unitOfWork.GuardarCambiosAsync(ct);
        return ADto(cuenta, ficha);
    }

    public async Task CambiarContrasenaAsync(CambiarContrasenaDto dto, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var (cuenta, _) = await CargarAsync(ct);

        ExigirContrasena(cuenta, dto.PasswordActual);
        var nueva = PoliticaContrasena.Validar(dto.PasswordNueva);
        if (nueva == dto.PasswordActual)
            throw new DomainException("La contraseña nueva debe ser distinta de la actual.");

        cuenta.CambiarPassword(_hasher.Hashear(nueva));
        await _unitOfWork.GuardarCambiosAsync(ct);
    }

    private void ExigirContrasena(Usuario cuenta, string? password)
    {
        if (string.IsNullOrEmpty(password) || !_hasher.Verificar(password, cuenta.PasswordHash))
            throw new DomainException(MensajeContrasenaIncorrecta);
    }

    private async Task<(Usuario Cuenta, PacientePerfil Ficha)> CargarAsync(CancellationToken ct)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        var cuenta = await _usuarios.ObtenerPorIdAsync(_usuario.UsuarioId, ct)
            ?? throw new NoEncontradoException("la cuenta");
        var ficha = await _pacientes.ObtenerPorIdAsync(pacienteId, ct)
            ?? throw new NoEncontradoException("la ficha del paciente");
        return (cuenta, ficha);
    }

    private static MisDatosDto ADto(Usuario cuenta, PacientePerfil ficha) =>
        new(ficha.Nombre, ficha.Apellido, ficha.Dni, ficha.FechaNacimiento, ficha.Domicilio, ficha.Telefono, cuenta.Email);
}
