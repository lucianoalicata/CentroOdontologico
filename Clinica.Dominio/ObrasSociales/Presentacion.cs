using Clinica.Dominio.Comun;

namespace Clinica.Dominio.ObrasSociales;

/// <summary>
/// Prestaciones cubiertas de un mes que la clínica le cobra a una obra social.
/// - Planilla (Círculo Odontológico): se imprime, se presenta y luego se registra el resultado.
/// - Portal: cada prestación se carga en el portal de la obra social antes de presentar.
/// La presentación se cierra sola cuando todos los ítems tienen resultado.
/// </summary>
public class Presentacion : Entidad
{
    private readonly List<ItemPresentacion> _items = new();

    public int ObraSocialId { get; private set; }
    public ModalidadPresentacion Modalidad { get; private set; }
    public int Anio { get; private set; }
    public int Mes { get; private set; }
    public EstadoPresentacion Estado { get; private set; }
    public DateOnly? FechaPresentacion { get; private set; }
    public IReadOnlyCollection<ItemPresentacion> Items => _items.AsReadOnly();

    public decimal TotalPresentado => _items.Sum(i => i.Monto);
    public decimal TotalAceptado => _items.Where(i => i.Estado == EstadoItemPresentacion.Aceptado).Sum(i => i.Monto);
    public decimal TotalRechazado => _items.Where(i => i.Estado == EstadoItemPresentacion.Rechazado).Sum(i => i.Monto);

    protected Presentacion() { }

    public Presentacion(int obraSocialId, ModalidadPresentacion modalidad, int anio, int mes)
    {
        if (!Enum.IsDefined(modalidad))
            throw new DomainException("La modalidad de presentación no es válida.");
        if (mes is < 1 or > 12)
            throw new DomainException("El mes debe estar entre 1 y 12.");
        if (anio is < 2000 or > 2100)
            throw new DomainException("El año no es válido.");

        ObraSocialId = Guard.IdValido(obraSocialId, "Obra social");
        Modalidad = modalidad;
        Anio = anio;
        Mes = mes;
        Estado = EstadoPresentacion.Abierta;
    }

    /// <summary>Suma las prestaciones nuevas del período; las que ya están no se repiten.</summary>
    public void AgregarItems(IEnumerable<ItemPresentacion> nuevos)
    {
        ExigirEstado(EstadoPresentacion.Abierta, "Solo se agregan prestaciones a una presentación abierta.");
        var existentes = _items.Select(i => i.ItemCargoId).ToHashSet();
        _items.AddRange(nuevos.Where(n => existentes.Add(n.ItemCargoId)));
    }

    public void MarcarCargadoEnPortal(int itemCargoId, string codigoAutorizacion)
    {
        if (Modalidad != ModalidadPresentacion.PortalWeb)
            throw new DomainException("Esta obra social no usa portal: sus prestaciones se presentan en planilla.");
        ExigirEstado(EstadoPresentacion.Abierta, "La presentación ya fue presentada.");
        BuscarItem(itemCargoId).MarcarCargadoEnPortal(codigoAutorizacion);
    }

    public void Presentar(DateOnly fecha)
    {
        ExigirEstado(EstadoPresentacion.Abierta, "La presentación ya fue presentada.");
        if (_items.Count == 0)
            throw new DomainException("La presentación no tiene prestaciones.");

        var sinCargar = _items.Count(i => i.Estado != EstadoItemPresentacion.CargadoEnPortal);
        if (Modalidad == ModalidadPresentacion.PortalWeb && sinCargar > 0)
            throw new DomainException($"Faltan {sinCargar} prestaciones por cargar en el portal de la obra social.");

        FechaPresentacion = fecha;
        Estado = EstadoPresentacion.Presentada;
    }

    public void RegistrarResultado(int itemCargoId, bool aceptado, string? motivo)
    {
        ExigirEstado(EstadoPresentacion.Presentada, "El resultado se registra después de presentar.");
        BuscarItem(itemCargoId).RegistrarResultado(aceptado, motivo);

        if (_items.All(i => i.EstaResuelto))
            Estado = EstadoPresentacion.Cerrada;
    }

    /// <summary>
    /// Reparte lo que cubre la obra social de un cargo entre sus líneas, en proporción a cada
    /// subtotal. La última línea absorbe el redondeo para que la suma sea exacta.
    /// </summary>
    public static IReadOnlyList<decimal> RepartirMonto(decimal montoCubierto, IReadOnlyList<decimal> subtotales)
    {
        var total = subtotales.Sum();
        if (subtotales.Count == 0 || total == 0)
            return subtotales.Select(_ => 0m).ToList();

        var montos = subtotales.Take(subtotales.Count - 1)
            .Select(s => Math.Round(montoCubierto * s / total, 2, MidpointRounding.AwayFromZero))
            .ToList();
        montos.Add(montoCubierto - montos.Sum());
        return montos;
    }

    private ItemPresentacion BuscarItem(int itemCargoId) =>
        _items.FirstOrDefault(i => i.ItemCargoId == itemCargoId)
        ?? throw new DomainException("La prestación no pertenece a esta presentación.");

    private void ExigirEstado(EstadoPresentacion esperado, string mensaje)
    {
        if (Estado != esperado)
            throw new DomainException(mensaje);
    }
}
