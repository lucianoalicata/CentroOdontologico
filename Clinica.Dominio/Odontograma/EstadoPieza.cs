using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Registra una condición en una pieza (y opcionalmente en una superficie específica)
/// junto con su etapa clínica (Existente, Planificado o Realizado).
/// </summary>
public class EstadoPieza : Entidad
{
    public const int LongitudMaximaObservaciones = 500;

    public int PiezaOdontogramaId { get; private set; }
    public int CondicionDentalId { get; private set; }
    public string CondicionCodigo { get; private set; } = null!;
    public string CondicionNombre { get; private set; } = null!;
    public SuperficieDental? Superficie { get; private set; }
    public EtapaPieza Etapa { get; private set; }
    public string? Observaciones { get; private set; }
    public int? EntradaHistoriaClinicaId { get; private set; }

    protected EstadoPieza() { }

    internal EstadoPieza(
        int condicionDentalId,
        string condicionCodigo,
        string condicionNombre,
        EtapaPieza etapa,
        SuperficieDental? superficie = null,
        string? observaciones = null,
        int? entradaHistoriaClinicaId = null)
    {
        CondicionDentalId = Guard.IdValido(condicionDentalId, "Condición dental");
        CondicionCodigo = NormalizarCodigo(condicionCodigo);
        CondicionNombre = NormalizarNombre(condicionNombre);
        Etapa = ValidarEtapa(etapa);
        Superficie = ValidarSuperficie(superficie);
        Observaciones = NormalizarObservaciones(observaciones);
        EntradaHistoriaClinicaId = ValidarEntradaHistoria(entradaHistoriaClinicaId);
    }

    internal void Actualizar(
        EtapaPieza etapa,
        SuperficieDental? superficie = null,
        string? observaciones = null,
        int? entradaHistoriaClinicaId = null)
    {
        Etapa = ValidarEtapa(etapa);
        Superficie = ValidarSuperficie(superficie);
        Observaciones = NormalizarObservaciones(observaciones);
        EntradaHistoriaClinicaId = ValidarEntradaHistoria(entradaHistoriaClinicaId);
    }

    internal void AvanzarEtapa(EtapaPieza nuevaEtapa, int? entradaHistoriaClinicaId = null)
    {
        Etapa = ValidarEtapa(nuevaEtapa);
        if (entradaHistoriaClinicaId.HasValue)
            EntradaHistoriaClinicaId = ValidarEntradaHistoria(entradaHistoriaClinicaId);
    }

    private static string NormalizarCodigo(string? codigo)
    {
        var limpio = Guard.NoVacio(codigo, "El código de la condición");
        if (limpio.Length > CondicionDental.LongitudMaximaCodigo)
            throw new DomainException(
                $"El código de la condición no puede superar los {CondicionDental.LongitudMaximaCodigo} caracteres.");

        return limpio;
    }

    private static string NormalizarNombre(string? nombre)
    {
        var limpio = Guard.NoVacio(nombre, "El nombre de la condición");
        if (limpio.Length > CondicionDental.LongitudMaximaNombre)
            throw new DomainException(
                $"El nombre de la condición no puede superar los {CondicionDental.LongitudMaximaNombre} caracteres.");

        return limpio;
    }

    private static EtapaPieza ValidarEtapa(EtapaPieza etapa)
    {
        if (!Enum.IsDefined(etapa))
            throw new DomainException("La etapa de la pieza no es válida.");

        return etapa;
    }

    private static SuperficieDental? ValidarSuperficie(SuperficieDental? superficie)
    {
        if (superficie.HasValue && !Enum.IsDefined(superficie.Value))
            throw new DomainException("La superficie dental no es válida.");

        return superficie;
    }

    private static string? NormalizarObservaciones(string? observaciones)
    {
        if (string.IsNullOrWhiteSpace(observaciones))
            return null;

        var limpio = observaciones.Trim();
        if (limpio.Length > LongitudMaximaObservaciones)
            throw new DomainException(
                $"Las observaciones no pueden superar los {LongitudMaximaObservaciones} caracteres.");

        return limpio;
    }

    private static int? ValidarEntradaHistoria(int? entradaHistoriaClinicaId)
    {
        if (!entradaHistoriaClinicaId.HasValue)
            return null;

        return Guard.IdValido(entradaHistoriaClinicaId.Value, "Entrada de historia clínica");
    }
}