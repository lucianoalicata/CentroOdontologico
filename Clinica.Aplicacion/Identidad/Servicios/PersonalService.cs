using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad.Servicios;

/// <summary>
/// Gestión del personal por el administrador: alta de odontólogos y secretarías con su perfil,
/// baja y reactivación, y restablecimiento de contraseña.
/// - Un administrador no se da de baja ni restablece su propia contraseña desde acá.
/// - Un odontólogo con turnos pendientes no se da de baja: primero se reprograman o cancelan.
/// - Los pacientes no se gestionan acá: sus cuentas son del portal.
/// </summary>
public class PersonalService
{
    private readonly IPersonalRepository _personal;
    private readonly IUsuarioRepository _usuarios;
    private readonly IConsultaPersonal _consulta;
    private readonly IPasswordHasher _hasher;
    private readonly IUsuarioActual _usuario;
    private readonly IEjecutorTransacciones _transacciones;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReloj _reloj;

    public PersonalService(
        IPersonalRepository personal,
        IUsuarioRepository usuarios,
        IConsultaPersonal consulta,
        IPasswordHasher hasher,
        IUsuarioActual usuario,
        IEjecutorTransacciones transacciones,
        IUnitOfWork unitOfWork,
        IReloj reloj)
    {
        _personal = personal;
        _usuarios = usuarios;
        _consulta = consulta;
        _hasher = hasher;
        _usuario = usuario;
        _transacciones = transacciones;
        _unitOfWork = unitOfWork;
        _reloj = reloj;
    }

    public async Task<IReadOnlyList<PersonalDto>> ListarAsync(bool inactivos, CancellationToken ct = default)
    {
        ExigirAdministrador();
        return await _consulta.ListarAsync(inactivos, ct);
    }

    public async Task<PersonalDto> AltaOdontologoAsync(AltaOdontologoDto dto, CancellationToken ct = default)
    {
        ExigirAdministrador();
        ArgumentNullException.ThrowIfNull(dto);
        var usuario = await NuevoUsuarioAsync(dto.Nombre, dto.Apellido, dto.Email, dto.Password, RolUsuario.Odontologo, ct);
        // El perfil se valida antes de guardar nada (con un Id provisorio que se reemplaza).
        var matricula = new OdontologoPerfil(1, dto.Matricula, dto.Especialidad).Matricula;
        if (await _personal.ExisteMatriculaAsync(matricula, ct))
            throw new DomainException("Ya existe un odontólogo con esa matrícula.");

        await _transacciones.EjecutarAsync(async () =>
        {
            await _usuarios.AgregarAsync(usuario, ct);
            await _unitOfWork.GuardarCambiosAsync(ct);
            await _personal.AgregarOdontologoAsync(new OdontologoPerfil(usuario.Id, dto.Matricula, dto.Especialidad), ct);
            return await _unitOfWork.GuardarCambiosAsync(ct);
        }, ct);

        return await ObtenerDtoAsync(usuario.Id, ct);
    }

    public async Task<PersonalDto> AltaSecretariaAsync(AltaSecretariaDto dto, CancellationToken ct = default)
    {
        ExigirAdministrador();
        ArgumentNullException.ThrowIfNull(dto);
        var usuario = await NuevoUsuarioAsync(dto.Nombre, dto.Apellido, dto.Email, dto.Password, RolUsuario.Secretaria, ct);
        var legajo = new SecretariaPerfil(1, dto.Legajo).Legajo;
        if (await _personal.ExisteLegajoAsync(legajo, ct))
            throw new DomainException("Ya existe una secretaría con ese legajo.");

        await _transacciones.EjecutarAsync(async () =>
        {
            await _usuarios.AgregarAsync(usuario, ct);
            await _unitOfWork.GuardarCambiosAsync(ct);
            await _personal.AgregarSecretariaAsync(new SecretariaPerfil(usuario.Id, dto.Legajo), ct);
            return await _unitOfWork.GuardarCambiosAsync(ct);
        }, ct);

        return await ObtenerDtoAsync(usuario.Id, ct);
    }

    public async Task<PersonalDto> DarDeBajaAsync(int usuarioId, CancellationToken ct = default)
    {
        ExigirAdministrador();
        if (usuarioId == _usuario.UsuarioId)
            throw new DomainException("No podés darte de baja a vos mismo.");

        var (usuario, odontologo, secretaria) = await CargarPersonalAsync(usuarioId, ct);
        if (odontologo is not null)
        {
            var pendientes = await _consulta.ContarTurnosPendientesAsync(
                odontologo.Id, DateOnly.FromDateTime(_reloj.AhoraEnClinica), ct);
            if (pendientes > 0)
                throw new DomainException(
                    $"El odontólogo tiene {pendientes} turno(s) pendiente(s). Reprogramalos o cancelalos antes de darlo de baja.");
        }

        usuario.Desactivar();
        odontologo?.Desactivar();
        secretaria?.Desactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ObtenerDtoAsync(usuarioId, ct);
    }

    public async Task<PersonalDto> ReactivarAsync(int usuarioId, CancellationToken ct = default)
    {
        ExigirAdministrador();
        var (usuario, odontologo, secretaria) = await CargarPersonalAsync(usuarioId, ct);

        usuario.Reactivar();
        odontologo?.Reactivar();
        secretaria?.Reactivar();
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ObtenerDtoAsync(usuarioId, ct);
    }

    /// <summary>
    /// Asigna una contraseña provisoria que el administrador le comunica a la persona. Cumple la
    /// política de contraseñas. La propia se cambia desde la sesión, no desde acá.
    /// </summary>
    public async Task RestablecerContrasenaAsync(int usuarioId, RestablecerContrasenaDto dto, CancellationToken ct = default)
    {
        ExigirAdministrador();
        ArgumentNullException.ThrowIfNull(dto);
        if (usuarioId == _usuario.UsuarioId)
            throw new DomainException("Tu propia contraseña no se restablece desde la gestión del personal.");

        var (usuario, _, _) = await CargarPersonalAsync(usuarioId, ct);
        if (!usuario.Activo)
            throw new DomainException("Reactivá la cuenta antes de restablecer su contraseña.");

        usuario.CambiarPassword(_hasher.Hashear(PoliticaContrasena.Validar(dto.PasswordNueva)));
        await _unitOfWork.GuardarCambiosAsync(ct);
    }

    private async Task<Usuario> NuevoUsuarioAsync(
        string nombre, string apellido, string email, string password, RolUsuario rol, CancellationToken ct)
    {
        var valida = PoliticaContrasena.Validar(password);
        var usuario = new Usuario(nombre, apellido, email, _hasher.Hashear(valida), rol);
        if (await _usuarios.ExisteEmailAsync(usuario.Email, ct))
            throw new DomainException("Ya existe una cuenta con ese email.");
        return usuario;
    }

    /// <summary>Usuario del personal con sus perfiles; un paciente no es personal (404).</summary>
    private async Task<(Usuario Usuario, OdontologoPerfil? Odontologo, SecretariaPerfil? Secretaria)> CargarPersonalAsync(
        int usuarioId, CancellationToken ct)
    {
        Guard.IdValido(usuarioId, "Usuario");
        var usuario = await _personal.ObtenerUsuarioIncluyendoInactivosAsync(usuarioId, ct);
        if (usuario is null || !EsPersonal(usuario))
            throw new NoEncontradoException("el integrante del personal");

        return (usuario,
            await _personal.ObtenerOdontologoIncluyendoInactivosAsync(usuarioId, ct),
            await _personal.ObtenerSecretariaIncluyendoInactivosAsync(usuarioId, ct));
    }

    private static bool EsPersonal(Usuario usuario) =>
        usuario.TieneRol(RolUsuario.Odontologo) || usuario.TieneRol(RolUsuario.Secretaria)
        || usuario.TieneRol(RolUsuario.Administrador);

    private async Task<PersonalDto> ObtenerDtoAsync(int usuarioId, CancellationToken ct) =>
        await _consulta.ObtenerAsync(usuarioId, ct) ?? throw new NoEncontradoException("el integrante del personal");

    private void ExigirAdministrador()
    {
        if (!_usuario.TieneRol(nameof(RolUsuario.Administrador)))
            throw new AccesoDenegadoException("La gestión del personal es solo para el administrador.");
    }
}
