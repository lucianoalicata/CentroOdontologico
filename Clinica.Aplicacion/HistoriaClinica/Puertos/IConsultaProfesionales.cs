namespace Clinica.Aplicacion.HistoriaClinica.Puertos;

/// <summary>Nombres de los profesionales (módulo Identidad) para mostrar quién hizo cada atención.</summary>
public interface IConsultaProfesionales
{
    /// <summary>"Apellido, Nombre" de cada odontólogo, incluidos los dados de baja.</summary>
    Task<IReadOnlyDictionary<int, string>> ObtenerNombresOdontologosAsync(
        IEnumerable<int> odontologoIds, CancellationToken ct = default);
}
