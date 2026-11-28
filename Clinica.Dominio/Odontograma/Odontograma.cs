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
            entradaHistoriaClinicaId);
    }

    public void QuitarEstadoPieza(int codigoFdi, int estadoPiezaId)
    {
        AsegurarEditable();

        var pieza = _piezas.FirstOrDefault(p => p.CodigoFdi == codigoFdi)
            ?? throw new DomainException($"La pieza FDI '{codigoFdi}' no tiene registros en este odontograma.");

        pieza.QuitarEstado(estadoPiezaId);
    }

    /// <summary>
    /// Cierra el odontograma. Si es de tipo Inicial, pasa a ser inmutable ante futuras modificaciones.
    /// </summary>
    public void Cerrar(int usuarioId)
    {
        Guard.IdValido(usuarioId, "Usuario que cierra el odontograma");

        if (EstaCerrado)
            throw new DomainException("El odontograma ya se encuentra cerrado.");

        EstaCerrado = true;
        FechaCierre = DateTime.UtcNow;
        CerradoPor = usuarioId;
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