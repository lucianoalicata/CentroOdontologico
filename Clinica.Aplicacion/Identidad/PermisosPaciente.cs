using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Dominio.Identidad;

namespace Clinica.Aplicacion.Identidad;

/// <summary>
/// Pertenencia en el portal: las operaciones del paciente actúan siempre sobre su propio perfil,
/// que sale de la sesión y nunca de la solicitud.
/// </summary>
public static class PermisosPaciente
{
    public static int ExigirPacienteActual(IUsuarioActual usuario)
    {
        if (!usuario.TieneRol(nameof(RolUsuario.Paciente)) || usuario.PacienteId is not > 0)
            throw new AccesoDenegadoException("Esta operación es solo para pacientes con una ficha vinculada.");
        return usuario.PacienteId.Value;
    }
}
