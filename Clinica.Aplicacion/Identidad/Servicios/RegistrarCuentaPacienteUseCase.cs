using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad.Servicios;

/// <summary>
/// Crea la cuenta web de un paciente y la vincula a su ficha.
/// - Si la clínica ya tiene una ficha con ese DNI, la vincula cuando la fecha de nacimiento
///   coincide (prueba de titularidad). Los datos de la ficha no se modifican.
/// - Si no hay ficha, la crea con los datos informados.
/// Usuario y perfil se guardan en una transacción y el paciente queda con la sesión iniciada.
/// </summary>
public class RegistrarCuentaPacienteUseCase
{
    // Mismo texto para "no coincide" y "datos inválidos de la ficha": no revela qué dato falló.
    public const string MensajeIdentidadNoConfirmada =
        "Los datos no coinciden con la ficha que tiene la clínica. Acercate a recepción para crear tu cuenta.";

    private readonly IUsuarioRepository _usuarios;
    private readonly IPacienteRepository _pacientes;
    private readonly IPasswordHasher _hasher;
    private readonly IAuthService _auth;
    private readonly IEjecutorTransacciones _transacciones;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReloj _reloj;

    public RegistrarCuentaPacienteUseCase(
        IUsuarioRepository usuarios,
        IPacienteRepository pacientes,
        IPasswordHasher hasher,
        IAuthService auth,
        IEjecutorTransacciones transacciones,
        IUnitOfWork unitOfWork,
        IReloj reloj)
    {
        _usuarios = usuarios;
        _pacientes = pacientes;
        _hasher = hasher;
        _auth = auth;
        _transacciones = transacciones;
        _unitOfWork = unitOfWork;
        _reloj = reloj;
    }

    public async Task<AuthResponseDto> EjecutarAsync(RegistroPacienteDto dto, CancellationToken ct = default)
    {
        var password = PoliticaContrasena.Validar(dto.Password);
        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);

        // La ficha nueva se arma antes de guardar nada: valida DNI, fecha, teléfono y largos.
        var fichaNueva = new PacientePerfil(
            dto.Nombre, dto.Apellido, dto.Dni, dto.Telefono, dto.FechaNacimiento, hoy, dto.Domicilio);

        var existente = await _pacientes.ObtenerPorDniIncluyendoInactivosAsync(fichaNueva.Dni, ct);
        if (existente is not null)
        {
            if (existente.TieneCuentaWeb)
                throw new DomainException(
                    "Ya existe una cuenta para ese DNI. Iniciá sesión o pedí ayuda en recepción.");
            if (!existente.CoincideIdentidad(dto.FechaNacimiento))
                throw new DomainException(MensajeIdentidadNoConfirmada);
        }

        var ficha = existente ?? fichaNueva;
        // El usuario se crea con el nombre de la ficha: si ya existía, es el que registró la clínica.
        var usuario = new Usuario(ficha.Nombre, ficha.Apellido, dto.Email, _hasher.Hashear(password), RolUsuario.Paciente);

        if (await _usuarios.ExisteEmailAsync(usuario.Email, ct))
            throw new DomainException("Ya existe una cuenta con ese email.");

        await _transacciones.EjecutarAsync(async () =>
        {
            await _usuarios.AgregarAsync(usuario, ct);
            await _unitOfWork.GuardarCambiosAsync(ct); // la base asigna el Id del usuario

            if (existente is null)
                await _pacientes.AgregarAsync(ficha, ct);
            else if (!existente.Activo)
                existente.Reactivar();

            ficha.VincularUsuario(usuario.Id);
            return await _unitOfWork.GuardarCambiosAsync(ct);
        }, ct);

        return await _auth.LoginAsync(new LoginDto(usuario.Email, password), ct);
    }
}
