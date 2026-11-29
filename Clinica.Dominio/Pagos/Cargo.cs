using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Pagos;

/// <summary>
/// Deuda generada por una atención, un presupuesto aceptado o una carga manual. Con cobertura,
/// una parte la cobra la clínica a la obra social y el resto va a la cuenta corriente del
/// paciente. Es un dato financiero: no se borra; un error se anula con motivo y autor.
/// </summary>
public class Cargo : Entidad
{
    public const int LongitudMaximaConcepto = 200;
    public const int LongitudMaximaMotivoAnulacion = 300;
    public const int CuotasMinimas = 2;
    public const int CuotasMaximas = 24;

    private readonly List<ItemCargo> _items = new();
    private readonly List<Cuota> _cuotas = new();
    private readonly List<Pago> _pagos = new();

    /// <summary>Referencia a PacientePerfil.Id (otro módulo, solo por Id).</summary>
    public int PacienteId { get; private set; }

    /// <summary>Fecha de la prestación; define el período en que se presenta a la obra social.</summary>
    public DateOnly Fecha { get; private set; }

    public string Concepto { get; private set; } = null!;
    public OrigenCargo Origen { get; private set; }
    public int? TurnoId { get; private set; }
    public int? EntradaHistoriaClinicaId { get; private set; }
    public int? PresupuestoId { get; private set; }

    public int? ObraSocialId { get; private set; }
    public string? NumeroAfiliado { get; private set; }
    public decimal PorcentajeCobertura { get; private set; }

    public decimal Total { get; private set; }
    public decimal MontoObraSocial { get; private set; }
    public decimal MontoPaciente { get; private set; }

    public bool Anulado { get; private set; }
    public string? MotivoAnulacion { get; private set; }
    public int? AnuladoPor { get; private set; }
    public DateTime? FechaAnulacion { get; private set; }

    public IReadOnlyCollection<ItemCargo> Items => _items.AsReadOnly();
    public IReadOnlyCollection<Cuota> Cuotas => _cuotas.AsReadOnly();
    public IReadOnlyCollection<Pago> Pagos => _pagos.AsReadOnly();

    public bool TieneCobertura => ObraSocialId.HasValue;
    public decimal Pagado => _pagos.Sum(p => p.Monto);

    /// <summary>Lo que resta pagar del paciente. Un cargo anulado no adeuda nada.</summary>
    public decimal Saldo => Anulado ? 0m : MontoPaciente - Pagado;

    public bool EstaSaldado => !Anulado && Saldo == 0m;

    protected Cargo() { }

    public Cargo(
        int pacienteId,
        DateOnly fecha,
        string concepto,
        OrigenCargo origen,
        IEnumerable<ItemCargo> items,
        CoberturaCargo? cobertura = null,
        int? turnoId = null,
        int? entradaHistoriaClinicaId = null,
        int? presupuestoId = null)
    {
        if (!Enum.IsDefined(origen))
            throw new DomainException("El origen del cargo no es válido.");

        PacienteId = Guard.IdValido(pacienteId, "Paciente");
        Fecha = fecha;
        Concepto = Guard.Texto(concepto, LongitudMaximaConcepto, "Concepto");
        Origen = origen;
        TurnoId = IdOpcional(turnoId, "Turno");
        EntradaHistoriaClinicaId = IdOpcional(entradaHistoriaClinicaId, "Entrada de historia clínica");
        PresupuestoId = IdOpcional(presupuestoId, "Presupuesto");

        _items.AddRange(items);
        if (_items.Count == 0)
            throw new DomainException("El cargo debe tener al menos una prestación.");

        Total = _items.Sum(i => i.Subtotal);
        if (cobertura is not null)
        {
            ObraSocialId = cobertura.ObraSocialId;
            NumeroAfiliado = cobertura.NumeroAfiliado;
            PorcentajeCobertura = cobertura.Porcentaje;
        }

        MontoObraSocial = Dinero.Porcentaje(Total, PorcentajeCobertura);
        MontoPaciente = Total - MontoObraSocial;
    }

    /// <summary>
    /// Arma un plan de cuotas mensuales por lo que paga el paciente. Se reparte en partes
    /// iguales y la diferencia de redondeo va a la última cuota.
    /// </summary>
    public void FinanciarEnCuotas(int cantidad, DateOnly primerVencimiento)
    {
        ExigirVigente();
        if (cantidad is < CuotasMinimas or > CuotasMaximas)
            throw new DomainException($"La cantidad de cuotas debe estar entre {CuotasMinimas} y {CuotasMaximas}.");
        if (_cuotas.Count > 0)
            throw new DomainException("El cargo ya tiene un plan de cuotas.");
        if (_pagos.Count > 0)
            throw new DomainException("No se puede financiar un cargo que ya tiene pagos.");
        if (MontoPaciente <= 0)
            throw new DomainException("El cargo no tiene importe a cargo del paciente.");

        var monto = Math.Floor(MontoPaciente / cantidad * 100m) / 100m;
        for (var numero = 1; numero <= cantidad; numero++)
        {
            var importe = numero == cantidad ? MontoPaciente - monto * (cantidad - 1) : monto;
            _cuotas.Add(new Cuota(numero, importe, primerVencimiento.AddMonths(numero - 1)));
        }
    }

    public Pago RegistrarPago(decimal monto, MedioPago medio, DateTime fechaUtc, int usuarioId)
    {
        ExigirVigente();
        if (!Enum.IsDefined(medio))
            throw new DomainException("El medio de pago no es válido.");
        if (monto <= 0)
            throw new DomainException("El monto del pago debe ser mayor a cero.");
        if (monto > Saldo)
            throw new DomainException($"El pago supera el saldo del cargo ({Saldo:N2}).");

        var primeraImpaga = EstadoDeCuotas().FirstOrDefault(e => !e.EstaPaga)?.Cuota.Numero;
        var pago = new Pago(monto, medio, fechaUtc, Guard.IdValido(usuarioId, "Usuario"), primeraImpaga);
        _pagos.Add(pago);
        return pago;
    }

    /// <summary>Lo pagado de cada cuota: los pagos cancelan las cuotas en orden, la más antigua primero.</summary>
    public IReadOnlyList<EstadoCuota> EstadoDeCuotas()
    {
        var disponible = Pagado;
        var estado = new List<EstadoCuota>();
        foreach (var cuota in _cuotas.OrderBy(c => c.Numero))
        {
            var pagado = Math.Min(cuota.Monto, disponible);
            disponible -= pagado;
            estado.Add(new EstadoCuota(cuota, pagado));
        }
        return estado;
    }

    public void Anular(string motivo, int usuarioId, DateTime fechaUtc)
    {
        ExigirVigente();
        if (_pagos.Count > 0)
            throw new DomainException("No se puede anular un cargo que tiene pagos registrados.");

        MotivoAnulacion = Guard.Texto(motivo, LongitudMaximaMotivoAnulacion, "Motivo de anulación");
        AnuladoPor = Guard.IdValido(usuarioId, "Usuario");
        FechaAnulacion = fechaUtc;
        Anulado = true;
    }

    private void ExigirVigente()
    {
        if (Anulado)
            throw new DomainException("El cargo está anulado.");
    }

    private static int? IdOpcional(int? id, string campo) => id.HasValue ? Guard.IdValido(id.Value, campo) : null;
}

public sealed record EstadoCuota(Cuota Cuota, decimal Pagado)
{
    public decimal Saldo => Cuota.Monto - Pagado;
    public bool EstaPaga => Saldo == 0m;
}
