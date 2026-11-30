using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Representa una pieza dental (notación FDI) dentro de un odontograma y sus estados clínicos.
/// Cada estado es una condición en la pieza completa o en una de sus superficies.
/// </summary>
public class PiezaOdontograma : Entidad
{
    private readonly List<EstadoPieza> _estados = new();

    public int OdontogramaId { get; private set; }
    public int CodigoFdi { get; private set; }
    /// <summary>Todos los registros de la pieza, incluidos los reemplazados (historial).</summary>
    public IReadOnlyCollection<EstadoPieza> Estados => _estados.AsReadOnly();

    /// <summary>
    /// Estado actual de la pieza: el último registro de cada condición en cada superficie.
    /// En el odontograma inicial coincide con <see cref="Estados"/>; en el evolutivo descarta
    /// los registros que fueron reemplazados por uno posterior.
    /// </summary>
    public IReadOnlyList<EstadoPieza> EstadosVigentes => EstadosVigentesAl(null);

    /// <summary>
    /// Estado de la pieza con los registros anteriores al instante indicado (UTC): cómo estaba en una
    /// atención pasada. Sin límite, es el estado actual.
    /// </summary>
    public IReadOnlyList<EstadoPieza> EstadosVigentesAl(DateTime? antesDeUtc) =>
        EnOrdenDeRegistro()
            .Where(e => antesDeUtc is null || e.FechaCreacion < antesDeUtc.Value)
            .GroupBy(e => (e.CondicionDentalId, e.Superficie))
            .Select(g => g.Last())
            .ToList();

    /// <summary>Los Id son correlativos; los registros sin guardar (Id 0) son los más recientes.</summary>
    private IEnumerable<EstadoPieza> EnOrdenDeRegistro() =>
        _estados
            .Select((estado, posicion) => (estado, posicion))
            .OrderBy(x => x.estado.Id == 0 ? int.MaxValue : x.estado.Id)
            .ThenBy(x => x.posicion)
            .Select(x => x.estado);

    protected PiezaOdontograma() { }

    internal PiezaOdontograma(int codigoFdi)
    {
        CodigoFdi = NotacionFdi.Validar(codigoFdi);
    }

    /// <param name="conservarHistorial">
    /// True en el odontograma evolutivo: cada registro se agrega y el anterior queda en el historial.
    /// False en el inicial (borrador hasta que se cierra): se corrige el registro existente.
    /// </param>
    internal EstadoPieza RegistrarEstado(
        CondicionDental condicion,
        EtapaPieza etapa,
        SuperficieDental? superficie,
        string? observaciones,
        int? entradaHistoriaClinicaId,
        bool conservarHistorial)
    {
        ArgumentNullException.ThrowIfNull(condicion);
        if (!condicion.Activa)
            throw new DomainException($"La condición '{condicion.Nombre}' no se encuentra activa.");

        if (!condicion.AplicaPorSuperficie && superficie.HasValue)
            throw new DomainException($"La condición '{condicion.Nombre}' aplica a la pieza completa y no a una superficie.");

        AnatomiaDental.ValidarSuperficie(CodigoFdi, superficie);

        var existente = conservarHistorial
            ? null
            : _estados.FirstOrDefault(e => e.CondicionDentalId == condicion.Id && e.Superficie == superficie);

        if (existente is not null)
        {
            existente.Actualizar(etapa, superficie, observaciones, entradaHistoriaClinicaId);
            return existente;
        }

        var nuevo = new EstadoPieza(
            condicion.Id,
            condicion.Codigo,
            condicion.Nombre,
            etapa,
            superficie,
            observaciones,
            entradaHistoriaClinicaId);

        _estados.Add(nuevo);
        return nuevo;
    }

    internal void QuitarEstado(int estadoPiezaId)
    {
        var estado = _estados.FirstOrDefault(e => e.Id == estadoPiezaId)
            ?? throw new DomainException("El estado indicado no pertenece a la pieza.");

        _estados.Remove(estado);
    }
}