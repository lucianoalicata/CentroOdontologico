using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Pagos;

/// <summary>
/// Datos de una prestación tal como se cotizó o cobró (código, título y precio del momento),
/// compartidos por los ítems de presupuestos y de cargos. Editar el catálogo no los altera.
/// </summary>
public abstract class LineaPrestacion : Entidad
{
    public const int LongitudMaximaCodigo = 20;
    public const int LongitudMaximaTitulo = 200;
    public const int CantidadMaxima = 99;

    public string Codigo { get; private set; } = null!;
    public string Titulo { get; private set; } = null!;
    public decimal PrecioUnitario { get; private set; }
    public int Cantidad { get; private set; }
    public int? PiezaDental { get; private set; }

    public decimal Subtotal => PrecioUnitario * Cantidad;

    protected LineaPrestacion() { }

    protected LineaPrestacion(string codigo, string titulo, decimal precioUnitario, int cantidad, int? piezaDental)
    {
        Codigo = Guard.Texto(codigo, LongitudMaximaCodigo, "Código");
        Titulo = Guard.Texto(titulo, LongitudMaximaTitulo, "Título");
        PrecioUnitario = Guard.NoNegativo(precioUnitario, "Precio");
        if (cantidad is < 1 or > CantidadMaxima)
            throw new DomainException($"La cantidad debe estar entre 1 y {CantidadMaxima}.");
        Cantidad = cantidad;
        PiezaDental = piezaDental;
    }
}

public class ItemPresupuesto : LineaPrestacion
{
    public int PresupuestoId { get; private set; }

    protected ItemPresupuesto() { }

    public ItemPresupuesto(string codigo, string titulo, decimal precioUnitario, int cantidad = 1, int? piezaDental = null)
        : base(codigo, titulo, precioUnitario, cantidad, piezaDental) { }
}

public class ItemCargo : LineaPrestacion
{
    public int CargoId { get; private set; }

    protected ItemCargo() { }

    public ItemCargo(string codigo, string titulo, decimal precioUnitario, int cantidad = 1, int? piezaDental = null)
        : base(codigo, titulo, precioUnitario, cantidad, piezaDental) { }
}
