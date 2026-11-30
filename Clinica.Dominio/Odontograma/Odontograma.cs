using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Raíz del agregado de Odontograma para un paciente.
/// Puede ser Inicial (queda inmutable al cerrarse) o Evolutivo.
/// </summary>
public class Odontograma : Entidad
{
    private readonly List<PiezaOdontograma> _piezas = new();

    public int PacienteId { get; private set; }
    public TipoOdontograma Tipo { get; private set; }
    public bool EstaCerrado { get; private set; }
    public DateTime? FechaCierre { get; private set; }
    public int? CerradoPor { get; private set; }
    public IReadOnlyCollection<PiezaOdontograma> Piezas => _piezas.AsReadOnly();

    protected Odontograma() { }

    private Odontograma(int pacienteId, TipoOdontograma tipo)
    {
        if (!Enum.IsDefined(tipo))
            throw new DomainException("El tipo de odontograma no es válido.");

        PacienteId = Guard.IdValido(pacienteId, "Paciente");
        Tipo = tipo;
        EstaCerrado = false;
    }

    public static Odontograma CrearInicial(int pacienteId) =>
        new(pacienteId, TipoOdontograma.Inicial);

    public static Odontograma CrearEvolutivo(int pacienteId) =>
        new(pacienteId, TipoOdontograma.Evolutivo);

    public EstadoPieza RegistrarEstadoPieza(
        int codigoFdi,
        CondicionDental condicion,
        EtapaPieza etapa,
        SuperficieDental? superficie = null,
        string? observaciones = null,
        int? entradaHistoriaClinicaId = null)
    {
        AsegurarEditable();

        var pieza = ObtenerOCrearPieza(codigoFdi);
        return pieza.RegistrarEstado(
            condicion,
            etapa,
            superficie,
            observaciones,
            entradaHistoriaClinicaId,
            conservarHistorial: Tipo == TipoOdontograma.Evolutivo);
    }

    /// <summary>
    /// Quita un registro cargado por error. Solo en el odontograma inicial mientras está abierto:
    /// el evolutivo es un registro clínico y sus cambios se asientan con un estado nuevo.
    /// </summary>
    public void QuitarEstadoPieza(int codigoFdi, int estadoPiezaId)
    {
        if (Tipo == TipoOdontograma.Evolutivo)
            throw new DomainException(
                "Los registros del odontograma evolutivo no se eliminan: registrá el nuevo estado de la pieza.");

        AsegurarEditable();

        var pieza = _piezas.FirstOrDefault(p => p.CodigoFdi == codigoFdi)
            ?? throw new DomainException($"La pieza FDI '{codigoFdi}' no tiene registros en este odontograma.");

        pieza.QuitarEstado(estadoPiezaId);
    }

    /// <summary>
    /// Cierra el odontograma inicial: pasa a ser inmutable y desde ese momento la evolución
    /// del paciente se registra en el odontograma evolutivo, que no se cierra.
    /// </summary>
    public void Cerrar(int usuarioId, DateTime fechaUtc)
    {
        Guard.IdValido(usuarioId, "Usuario que cierra el odontograma");

        if (Tipo != TipoOdontograma.Inicial)
            throw new DomainException("Solo se cierra el odontograma inicial; el evolutivo sigue abierto.");

        if (EstaCerrado)
            throw new DomainException("El odontograma ya se encuentra cerrado.");

        EstaCerrado = true;
        FechaCierre = fechaUtc;
        CerradoPor = usuarioId;
    }

    /// <summary>
    /// Motivo por el que no se pueden registrar estados, o null si se puede.
    /// El inicial se carga hasta que se cierra; el evolutivo se habilita cuando el inicial
    /// del paciente está cerrado, porque registra la evolución a partir de ese punto de partida.
    /// </summary>
    public string? MotivoDeSoloLectura(bool inicialCerrado) => Tipo switch
    {
        TipoOdontograma.Inicial when EstaCerrado => "El odontograma inicial está cerrado y es inmutable.",
        TipoOdontograma.Evolutivo when !inicialCerrado =>
            "El odontograma evolutivo se habilita cuando se cierra el odontograma inicial.",
        _ => null
    };

    /// <summary>
    /// Estado actual de la boca por pieza. En el evolutivo parte del inicial cerrado y le aplica
    /// los registros posteriores: para cada condición y superficie vale el último registro.
    /// </summary>
    /// <param name="antesDeUtc">Si se indica, el estado con los registros anteriores a ese instante (vista histórica).</param>
    public IReadOnlyList<(int CodigoFdi, IReadOnlyList<EstadoPieza> Estados)> EstadoActual(
        Odontograma? inicial = null, DateTime? antesDeUtc = null)
    {
        var baseInicial = Tipo == TipoOdontograma.Evolutivo && inicial is { Tipo: TipoOdontograma.Inicial }
            ? inicial.Piezas
            : [];

        return baseInicial
            .Concat(_piezas)
            .GroupBy(p => p.CodigoFdi)
            .Select(g => (
                CodigoFdi: g.Key,
                Estados: (IReadOnlyList<EstadoPieza>)g
                    .SelectMany(p => p.EstadosVigentesAl(antesDeUtc))
                    .GroupBy(e => (e.CondicionDentalId, e.Superficie))
                    .Select(e => e.Last())
                    .ToList()))
            .Where(p => p.Estados.Count > 0)
            .OrderBy(p => p.CodigoFdi)
            .ToList();
    }

    private PiezaOdontograma ObtenerOCrearPieza(int codigoFdi)
    {
        var pieza = _piezas.FirstOrDefault(p => p.CodigoFdi == codigoFdi);
        if (pieza is not null)
            return pieza;

        pieza = new PiezaOdontograma(codigoFdi);
        _piezas.Add(pieza);
        return pieza;
    }

    private void AsegurarEditable()
    {
        if (Tipo == TipoOdontograma.Inicial && EstaCerrado)
            throw new DomainException("El odontograma inicial está cerrado y es inmutable.");
    }
}