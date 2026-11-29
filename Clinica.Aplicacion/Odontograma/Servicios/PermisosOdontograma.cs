using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;

namespace Clinica.Aplicacion.Odontograma.Servicios;

internal static class PermisosOdontograma
{
    private const string RolOdontologo = "Odontologo";
    private const string RolAdministrador = "Administrador";

    public static int ExigirOdontologo(IUsuarioActual usuario)
    {
        if (!usuario.TieneRol(RolOdontologo) || !usuario.OdontologoId.HasValue || usuario.OdontologoId.Value <= 0)
            throw new AccesoDenegadoException("Solo un odontólogo puede realizar esta operación.");

        return usuario.OdontologoId.Value;
    }

    public static void ExigirConsulta(IUsuarioActual usuario)
    {
        if (!usuario.TieneRol(RolOdontologo) && !usuario.TieneRol(RolAdministrador))
            throw new AccesoDenegadoException("No tiene permisos para consultar el odontograma.");
    }
}