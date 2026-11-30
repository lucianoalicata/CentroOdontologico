using Clinica.Dominio.Comun;

namespace Clinica.Dominio.HistoriaClinica;

/// <summary>
/// Historia clínica de un paciente (una por paciente). Raíz del módulo: las entradas
/// se agregan únicamente mediante <see cref="AgregarEntrada"/>.
/// Se llama HistoriaClinicaPaciente y no HistoriaClinica porque una clase con el mismo nombre
/// que el namespace del módulo no se puede usar desde las otras capas (error CS0118).
/// </summary>
public class HistoriaClinicaPaciente : Entidad
{
    public const int LongitudMaximaAlertas = 1000;

    private readonly List<EntradaHistoriaClinica> _entradas = new();

    /// <summary>Referencia a PacientePerfil.Id (solo por Id, sin navegación entre módulos).</summary>
    public int PacienteId { get; private set; }
    public string? AlertasMedicas { get; private set; }
    public IReadOnlyCollection<EntradaHistoriaClinica> Entradas => _entradas.AsReadOnly();

    protected HistoriaClinicaPaciente() { }

    public HistoriaClinicaPaciente(int pacienteId)
    {
        PacienteId = Guard.IdValido(pacienteId, "Paciente");
    }

    public void ActualizarAlertasMedicas(string? alertas)
    {
        if (string.IsNullOrWhiteSpace(alertas))
        {
            AlertasMedicas = null;
            return;
        }

        var limpio = alertas.Trim();
        if (limpio.Length > LongitudMaximaAlertas)
            throw new DomainException($"Las alertas médicas no pueden superar los {LongitudMaximaAlertas} caracteres.");
        AlertasMedicas = limpio;
    }

    /// <summary>
    /// Agrega una entrada nueva. Las entradas no se modifican: un error se corrige con una entrada
    /// nueva que referencia a la anterior (el caso de uso tiene que cargar la historia con sus entradas).
    /// Reglas de la corrección, para que quede una auditoría clara:
    /// - la entrada corregida pertenece a esta historia y la corrige el mismo profesional que la escribió;
    /// - se corrige la última versión (una entrada ya corregida no se vuelve a corregir);
    /// - el comentario explica el cambio y la corrección no se vincula a un turno.
    /// </summary>
    public EntradaHistoriaClinica AgregarEntrada(
        int odontologoId,
        string? comentario,
        IEnumerable<PrestacionRealizada>? prestaciones = null,
        int? corrigeEntradaId = null,
        int? turnoId = null)
    {
        if (corrigeEntradaId.HasValue)
            ValidarCorreccion(corrigeEntradaId.Value, odontologoId, comentario, turnoId);

        var entrada = new EntradaHistoriaClinica(odontologoId, comentario, prestaciones, corrigeEntradaId, turnoId);
        _entradas.Add(entrada);
        return entrada;
    }

    /// <summary>
    /// True si el odontólogo puede corregir la entrada: es su autor y la entrada no fue corregida
    /// todavía. Es la misma regla que aplica <see cref="AgregarEntrada"/>; se expone para que la
    /// interfaz ofrezca la acción solo cuando corresponde.
    /// </summary>
    public static bool AdmiteCorreccion(EntradaHistoriaClinica entrada, int odontologoId, bool yaCorregida) =>
        EsAutor(entrada, odontologoId) && !yaCorregida;

    private static bool EsAutor(EntradaHistoriaClinica entrada, int odontologoId) => entrada.OdontologoId == odontologoId;

    /// <summary>Id de la entrada que corrige a la indicada, o null si no fue corregida.</summary>
    public int? CorreccionDe(int entradaId) =>
        _entradas.Where(e => e.CorrigeEntradaId == entradaId).Select(e => (int?)e.Id).Max();

    private void ValidarCorreccion(int corrigeEntradaId, int odontologoId, string? comentario, int? turnoId)
    {
        var original = _entradas.FirstOrDefault(e => e.Id == corrigeEntradaId)
            ?? throw new DomainException("La entrada que se quiere corregir no pertenece a esta historia clínica.");

        if (!EsAutor(original, odontologoId))
            throw new DomainException("Solo el profesional que registró la entrada puede corregirla.");

        if (CorreccionDe(corrigeEntradaId) is { } corrector)
            throw new DomainException(
                $"La entrada ya fue corregida por la entrada #{corrector}. Si hace falta, corregí esa versión.");

        if (string.IsNullOrWhiteSpace(comentario))
            throw new DomainException("La corrección debe explicar el cambio en el comentario.");

        if (turnoId.HasValue)
            throw new DomainException("Una corrección no se vincula a un turno: se registra fuera de la atención.");
    }
}
