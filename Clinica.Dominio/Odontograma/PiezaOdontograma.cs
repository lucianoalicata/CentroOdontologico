using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Representa una pieza dental (notación FDI) dentro de un odontograma y sus estados clínicos.
/// </summary>
public class PiezaOdontograma : Entidad
{
    private readonly List<EstadoPieza> _estados = new();

    public int OdontogramaId { get; private set; }
    public int CodigoFdi { get; private set; }
    public IReadOnlyCollection<EstadoPieza> Estados => _estados.AsReadOnly();

    protected PiezaOdontograma() { }

    internal PiezaOdontograma(int codigoFdi)
    {
        CodigoFdi = NotacionFdi.Validar(codigoFdi);
    }

    internal EstadoPieza RegistrarEstado(
        CondicionDental condicion,
        EtapaPieza etapa,
        SuperficieDental? superficie = null,
        string? observaciones = null,
        int? entradaHistoriaClinicaId = null)
    {
        ArgumentNullException.ThrowIfNull(condicion);
        if (!condicion.Activa)
            throw new DomainException($"La condición '{condicion.Nombre}' no se encuentra activa.");

        if (!condicion.AplicaPorSuperficie && superficie.HasValue)
            throw new DomainException($"La condición '{condicion.Nombre}' aplica a la pieza completa y no a una superficie.");

        var existente = _estados.FirstOrDefault(e =>
            e.CondicionDentalId == condicion.Id && e.Superficie == superficie);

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