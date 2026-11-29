using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Identidad;

public class OdontologoPerfil : EntidadConBorradoLogico
{
    public const int LongitudMaximaMatricula = 30;
    public const int LongitudMaximaEspecialidad = 100;

    public int UsuarioId { get; private set; }
    public string Matricula { get; private set; } = null!;
    public string Especialidad { get; private set; } = null!;

    protected OdontologoPerfil() { }

    public OdontologoPerfil(int usuarioId, string matricula, string especialidad)
    {
        UsuarioId = Guard.IdValido(usuarioId, nameof(usuarioId));
        Matricula = Guard.Texto(matricula, LongitudMaximaMatricula, "Matrícula");
        Especialidad = Guard.Texto(especialidad, LongitudMaximaEspecialidad, "Especialidad");
    }
}