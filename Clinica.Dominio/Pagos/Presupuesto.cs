using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Pagos;

/// <summary>
/// Cotización de un tratamiento que arma el odontólogo. Si el paciente la acepta dentro de su
/// validez, se genera el cargo con los mismos ítems y precios.
/// </summary>
public class Presupuesto : Entidad
{
    public const int DiasDeValidez = 30;
    public const int LongitudMaximaObservaciones = 500;

    private readonly List<ItemPresupuesto> _items = new();

    public int PacienteId { get; private set; }
    public int OdontologoId { get; private set; }
    public DateOnly Fecha { get; private set; }
    public DateOnly Vencimiento { get; private set; }
    public string? Observaciones { get; private set; }
    public EstadoPresupuesto Estado { get; private set; }
    public IReadOnlyCollection<ItemPresupuesto> Items => _items.AsReadOnly();

    public decimal Total => _items.Sum(i => i.Subtotal);

    protected Presupuesto() { }

    public Presupuesto(int pacienteId, int odontologoId, DateOnly fecha, IEnumerable<ItemPresupuesto> items, string? observaciones)
    {
        PacienteId = Guard.IdValido(pacienteId, "Paciente");
        OdontologoId = Guard.IdValido(odontologoId, "Odontólogo");
        Fecha = fecha;
        Vencimiento = fecha.AddDays(DiasDeValidez);
        Observaciones = string.IsNullOrWhiteSpace(observaciones)
            ? null
            : Guard.LargoMaximo(observaciones.Trim(), LongitudMaximaObservaciones, "Observaciones");
        Estado = EstadoPresupuesto.Pendiente;

        _items.AddRange(items);
        if (_items.Count == 0)
            throw new DomainException("El presupuesto debe tener al menos una prestación.");
    }

    public bool EstaVencido(DateOnly hoy) => hoy > Vencimiento;

    public void Aceptar(DateOnly hoy)
    {
        ExigirPendiente();
        if (EstaVencido(hoy))
            throw new DomainException($"El presupuesto venció el {Vencimiento:dd/MM/yyyy}. Hay que armar uno nuevo.");
        Estado = EstadoPresupuesto.Aceptado;
    }

    public void Rechazar()
    {
        ExigirPendiente();
        Estado = EstadoPresupuesto.Rechazado;
    }

    /// <summary>Ítems para el cargo que se genera al aceptar, con los precios cotizados.</summary>
    public IReadOnlyList<ItemCargo> ItemsParaCargo() =>
        _items.Select(i => new ItemCargo(i.Codigo, i.Titulo, i.PrecioUnitario, i.Cantidad, i.PiezaDental)).ToList();

    private void ExigirPendiente()
    {
        if (Estado != EstadoPresupuesto.Pendiente)
            throw new DomainException("Solo se puede aceptar o rechazar un presupuesto pendiente.");
    }
}
