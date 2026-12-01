using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Identidad.Dtos;
using Clinica.Aplicacion.Identidad.Servicios;
using Clinica.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace Clinica.Api.Controllers;

// Controller fino: recibe, delega en AuthService y devuelve. Sin lógica de negocio.
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IUsuarioActual _usuarioActual;
    private readonly RegistrarCuentaPacienteUseCase _registrarCuentaPaciente;

    public AuthController(
        IAuthService auth,
        IUsuarioActual usuarioActual,
        RegistrarCuentaPacienteUseCase registrarCuentaPaciente)
    {
        _auth = auth;
        _usuarioActual = usuarioActual;
        _registrarCuentaPaciente = registrarCuentaPaciente;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(PoliticasLimite.Login)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<AuthResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(dto, ct));

    /// <summary>
    /// Crea la cuenta web de un paciente. Si la clínica ya tiene su ficha (mismo DNI y fecha de
    /// nacimiento), la vincula; si no, la crea. Devuelve la sesión iniciada.
    /// </summary>
    [HttpPost("registro")]
    [AllowAnonymous]
    [EnableRateLimiting(PoliticasLimite.Registro)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<AuthResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthResponseDto>> Registrar(RegistroPacienteDto dto, CancellationToken ct)
    {
        var sesion = await _registrarCuentaPaciente.EjecutarAsync(dto, ct);
        return CreatedAtAction(nameof(Me), sesion);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UsuarioSesionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioSesionDto>> Me(CancellationToken ct) =>
        Ok(await _auth.ObtenerSesionAsync(_usuarioActual.UsuarioId, ct));
}